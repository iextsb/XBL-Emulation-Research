//
// SGInfo.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
//  This provides a class that exposes ticket/auth client data from the security gateway.
//
//  To use it, simply instantiate SGInfo in front-door code, and use the gettable properties
//  on this object.  Note that due to current limitations in ASP.NET, this class will NOT
//  be able to get good auth data in environments where the SG is doing port translation.
//
// Xbox Online Common Managed Code
// Xbox Online Service
//
// Author: Ben Zotto (benzotto)
//

using System;
using System.Web;
using System.IO;
using System.Net;
using System.Text;
using System.Net.Sockets;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.ServiceModel;
using System.Collections.Generic;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.utilities;
using xonline.common.utilities2;

[assembly: XomAreaDefinition(XomAreaName.sginfotrace)]

namespace xonline.common.service
{
    [ComVisible(false)]
    public class CallSource
    {
        private const string CALL_SOURCE_INFO = "CallSourceInfo";

        public static bool IsVirtualInterfacePort( string viface, ushort port )
        {
            bool isVirtualInterface = false;
            IVirtualInterfaceInfo viinfo;

            viinfo = Config.GetVirtualInterface(viface);
            if (null != viinfo)
            {
                if (viinfo.Port == port)
                {
                    isVirtualInterface = true;
                }
            }

            return isVirtualInterface;
        }

        public static string Check(params string[] virtualInterfaces)
        {
            return Check(HttpContextAdapter.Current, virtualInterfaces);
        }

        public static string Check(HttpContext context, params string[] virtualInterfaces)
        {
            return Check(new HttpContextAdapter(context), virtualInterfaces);
        }

        public static string Check(HttpContextAdapter context, params string[] virtualInterfaces)
        {
            // Check the port the request was sent to
            ushort portUsed = (ushort)context.Request.LocalEP.Port;

            foreach (string virtualInterface in virtualInterfaces)
            {
                if (! IsVirtualInterfacePort(virtualInterface, portUsed)) continue;
                context.Items[CALL_SOURCE_INFO] = virtualInterface;
                return virtualInterface;
            }

            throw new XRLException(
                HResult.XONLINE_E_CALL_SOURCE_INVALID, XEvent.Id.SGINFO_CALL_SOURCE_INVALID,
                string.Format("'{0}' called through invalid port '{1}'", context.Request.Url, portUsed)
            );
        }

        public static ushort GetPort(HttpContext ctx)
        {
            // For some reason, HttpContext.Request.Url is rather slow.
            // To help us out, xrlscan has dropped the request port into an
            // HTTP header, which seems to be quicker than getting the port
            // out of the URL. If the header is there, use it.
            string serverPort = ctx.Request.Headers[XHttpHdr.SERVERPORT];
            if (serverPort != null)
            {
                // Strangely, while the REMOTE_PORT server variable returns the port in network
                // order, so we have to byte swap it, the SERVER_PORT server variable returns
                // the port in host order, so no byte swap is required. Very confusing.
                return Convert.ToUInt16(serverPort);
            }
            else
            {
                return (ushort)(ctx.Request.Url.Port);
            }
        }

        // set the call source directly.   this is used to fake
        // out the SG and is generally only used by INH servers
        public static void Set(HttpContext context, string virtualInterface)
        {
            context.Items[CALL_SOURCE_INFO] = virtualInterface;
        }

        public static void Set(HttpContextAdapter context, string virtualInterface)
        {
            context.Items[CALL_SOURCE_INFO] = virtualInterface;
        }

        public static string Get(HttpContext context)
        {
            return (string)context.Items[CALL_SOURCE_INFO];
        }

        public static string Get(HttpContextAdapter context)
        {
            return (string) context.Items[CALL_SOURCE_INFO];
        }
    }

    [ComVisible(false)]
    public struct XUIDAndTrust : IComparable
    {
        private const uint XONLINE_USER_GUEST_MASK           = 0x00000003;
        private const uint XONLINE_USER_VOICE_NOT_ALLOWED    = 0x00010000;
        private const uint XONLINE_USER_PURCHASE_NOT_ALLOWED = 0x00020000;
        private const uint XONLINE_USER_COUNTRY_MASK         = 0x0000FF00;
        private const uint XONLINE_USER_TIER_MASK            = 0x00F00000;
        private const uint XONLINE_USER_PARENTAL_CONTROLLED  = 0x01000000;
        private const uint XONLINE_USER_LANGUAGE_MASK        = 0x3E000000;

        public ulong    qwUserID;
        public uint     dwUserFlags;
        public float    userTrust;

        public static void SetUserFlagCountry(ref uint flags, uint country)
        {
            flags &= ~XONLINE_USER_COUNTRY_MASK;
            flags |= (country<<8) & XONLINE_USER_COUNTRY_MASK;
        }

        public static void SetUserFlagLanguage(ref uint flags, uint language)
        {
            flags &= ~XONLINE_USER_LANGUAGE_MASK;
            flags |= (language<<25) & XONLINE_USER_LANGUAGE_MASK;
        }

        public static void SetUserFlagTier(ref uint flags, uint tier)
        {
            flags &= ~XONLINE_USER_TIER_MASK;
            flags |= (tier<<20) & XONLINE_USER_TIER_MASK;
        }

        public XUIDAndTrust(ulong userID, uint userFlags, float paramUserTrust)
        {
            qwUserID = userID;
            dwUserFlags = userFlags;
            userTrust = paramUserTrust;
        }

        public int CompareTo(object obj)
        {
            return qwUserID.CompareTo(((XUIDAndTrust) obj).qwUserID);
        }

        public uint GuestNumber()
        {
            return dwUserFlags & XONLINE_USER_GUEST_MASK;
        }

        public bool IsGuest()
        {
            return (GuestNumber() != 0);
        }

        public byte UserCountry()
        {
            return (byte)((dwUserFlags & XONLINE_USER_COUNTRY_MASK) >> 8);
        }

        public byte UserTier()
        {
            return (byte)((dwUserFlags & XONLINE_USER_TIER_MASK) >> 20);
        }

        public byte UserLanguage()
        {
            return (byte)((dwUserFlags & XONLINE_USER_LANGUAGE_MASK) >> 25);
        }

        public bool CanPurchase()
        {
            return ((dwUserFlags & (XONLINE_USER_GUEST_MASK | XONLINE_USER_PURCHASE_NOT_ALLOWED)) == 0);
        }
    }

    [ComVisible(false)]
    public class BundledAuthData
    {
        public const ushort HTTP_HEADER_BUNDLED_AUTH_DATA_VERSION  = 1;
        public const ushort HTTP_HEADER_BUNDLED_AUTH_DATA_VERSION2 = 2;

        // don't use this constructor, please provide a flow token.
        // @@@ TODO deprecate this, and v1, eventually
        public BundledAuthData(uint paramTitleID, XUIDAndTrust[] paramUsers)
        {
            wBundledAuthDataVersion = HTTP_HEADER_BUNDLED_AUTH_DATA_VERSION;
            titleID = paramTitleID;
            users = paramUsers;
        }

        public BundledAuthData(uint paramTitleID, XUIDAndTrust[] paramUsers, Floken paramFlowToken)
        {
            wBundledAuthDataVersion = HTTP_HEADER_BUNDLED_AUTH_DATA_VERSION2;
            titleID = paramTitleID;
            users = paramUsers;
            flowToken = paramFlowToken;
        }

        public BundledAuthData(string base64EncodedString)
        {
            BinaryReader reader = new BinaryReader(new MemoryStream(Convert.FromBase64String(base64EncodedString)));

            wBundledAuthDataVersion = reader.ReadUInt16();
            if(wBundledAuthDataVersion == HTTP_HEADER_BUNDLED_AUTH_DATA_VERSION)
            {
                users = new XUIDAndTrust[reader.ReadUInt16()];
                titleID = reader.ReadUInt32();
                for (int i=0; i<users.Length; ++i)
                {
                    users[i] = new XUIDAndTrust(reader.ReadUInt64(), reader.ReadUInt32(), reader.ReadSingle());
                }
                flowToken = Floken.None;
            }
            else if (wBundledAuthDataVersion == HTTP_HEADER_BUNDLED_AUTH_DATA_VERSION2)
            {
                users = new XUIDAndTrust[reader.ReadUInt16()];
                titleID = reader.ReadUInt32();
                for (int i=0; i<users.Length; ++i)
                {
                    users[i] = new XUIDAndTrust(reader.ReadUInt64(), reader.ReadUInt32(), reader.ReadSingle());
                }
                flowToken = new Floken(reader);
            }
            else
            {
                throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_BAD_BUNDLED_AUTHDATA, "BundledAuthData: Auth data version ("
                    + wBundledAuthDataVersion + ") is incorrect!");
            }
        }

        public string GetBase64EncodedString()
        {
            MemoryStream memStream = new MemoryStream(users.Length * 16 + 8);

            BinaryWriter writer = new BinaryWriter(memStream);

            if (wBundledAuthDataVersion == HTTP_HEADER_BUNDLED_AUTH_DATA_VERSION)
            {
                writer.Write(wBundledAuthDataVersion);
                writer.Write((ushort)users.Length);
                writer.Write(titleID);
                for (int i=0; i<users.Length; ++i)
                {
                    writer.Write(users[i].qwUserID);
                    writer.Write(users[i].dwUserFlags);
                    writer.Write(users[i].userTrust);
                }
            }
            else if (wBundledAuthDataVersion == HTTP_HEADER_BUNDLED_AUTH_DATA_VERSION2)
            {
                writer.Write(wBundledAuthDataVersion);
                writer.Write((ushort)users.Length);
                writer.Write(titleID);
                for (int i=0; i<users.Length; ++i)
                {
                    writer.Write(users[i].qwUserID);
                    writer.Write(users[i].dwUserFlags);
                    writer.Write(users[i].userTrust);
                }
                flowToken.Write(writer);
            }
            else
            {
                throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_BAD_BUNDLED_AUTHDATA, 
                                               "BundledAuthData: Auth data version (" + wBundledAuthDataVersion + ") is incorrect!");
            }

            return Convert.ToBase64String(memStream.ToArray());
        }
 
        public readonly uint    titleID;
        public XUIDAndTrust[]   users;
        public readonly Floken  flowToken;

        private ushort          wBundledAuthDataVersion;

        public void VerifyTitleId(uint titleId)
        {
            if (AuthToggle.Off)
                return;

            if( titleId != titleID )
            {
                throw new ExceptionWithEventId( XEvent.Id.AUTHDATA_VERIFICATION_ERROR, "BundleAuthData.Verify: Title ID *" + titleId.ToString("X") + "* (Bundle says " + titleID.ToString("X") + ") cannot be verified.");
            }
        }


    }

    [ComVisible(false)]
    public class HTTPAuthData : SGInfo
    {
        public const ushort HTTP_HEADER_AUTH_DATA_VERSION = 3;

        // @@@ Note: don't call this function, it's deprecated. please provide a floken.  
        public HTTPAuthData( ) : this( 0, 0, 0, 0, 0, 0, 0, 0 )
        {

        }

        //use this ONLY if you are using XRL common code and won't have SGInfo available (like for tools)
        public HTTPAuthData( Floken flowToken ) : this( flowToken, 0, 0, 0, 0, 0, 0, 0, 0 )
        {

        }

        // @@@ Note: don't call this function, it's deprecated. please provide a floken.  
        public HTTPAuthData(ushort port, uint ip, ulong requestId, ulong userID, uint titleID, uint serviceId1, uint serviceId2)
            : this(Floken.None, port, ip, requestId, 0, userID, titleID, serviceId1, serviceId2)
        {
        }

        public HTTPAuthData(Floken flowToken, ushort port, uint ip, ulong requestId, ulong userID, uint titleID, uint serviceId1, uint serviceId2)
            : this(flowToken, port, ip, requestId, 0, userID, titleID, serviceId1, serviceId2)
        {
        }

        // @@@ Note: don't call this function, it's deprecated. please provide a floken.  
        public HTTPAuthData(ushort port, uint ip, ulong requestId, ulong xboxID, ulong userID, uint titleID, uint serviceId1, uint serviceId2)
            : this(Floken.None, port, ip, requestId, xboxID, userID, titleID, serviceId1, serviceId2)
        {
        }

        public HTTPAuthData(Floken flowToken, ushort port, uint ip, ulong requestId, ulong xboxID, ulong userID, uint titleID, uint serviceId1, uint serviceId2)
            : base(port, ip, requestId)
        {
            // Common code initialization
            Initialize( xboxID, titleID, flowToken);

            // Set the specified user
            xUsers[0] = new XUIDAndTrust(userID, 0, 0.0F);

            // Make sure that the rest of the user array is empty
            for( int i = 1; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                xUsers[i] = new XUIDAndTrust(0, 0, 0.0F);
            }

            // Count the number of users present in the ticket
            if (userID != 0)
            {
                dwNumUsers = 1;
            }

            // Explicitly set the privileges to be cleared
            for ( int i = 0; i < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; i++)
            {
                dwPrivileges[i]       = 0;
                for ( int u = 0; u < XOn.XONLINE_MAX_LOGON_USERS; u++ )
                {
                    dwUserPrivileges[u,i] = 0;
                }
            }

            // Process the supplied services
            SetService( serviceId1 );
            SetService( serviceId2 );

            // Create the alternate title ids
            for( int i = 0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
            {
                dwAltTitleID[i] = 0;
            }

            key = new byte[XOn.XONLINE_KEY_LENGTH];
        }

        // @@@ Note: don't call this function, it's deprecated. please provide a floken.  
        public HTTPAuthData(ushort port, uint ip, ulong requestId, ulong xboxID, XUIDAndTrust[] users, uint titleID, uint serviceId1, uint serviceId2)
            : this(Floken.None, port, ip, requestId, xboxID, users, titleID, serviceId1, serviceId2)
        {
        }

        public HTTPAuthData(Floken flowToken, ushort port, uint ip, ulong requestId, ulong xboxID, XUIDAndTrust[] users, uint titleID, uint serviceId1, uint serviceId2)
            : base(port, ip, requestId)
        {
            // Common Code Initialization
            Initialize( xboxID, titleID, flowToken);

            // Fill in the user array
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
                if (xUsers[i].qwUserID != 0)
                {
                    dwNumUsers++;
                }
            }

            // Explicitly set the privileges to be cleared
            for ( int i = 0; i < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; i++)
            {
                dwPrivileges[i] = 0;
                for ( int u = 0; u < XOn.XONLINE_MAX_LOGON_USERS; u++ )
                {
                    dwUserPrivileges[u,i] = 0;
                }
            }

            // Process the supplied services
            SetService( serviceId1 );
            SetService( serviceId2 );

            // Create the alternate title ids
            for( int i = 0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
            {
                dwAltTitleID[i] = 0;
            }

            key = new byte[XOn.XONLINE_KEY_LENGTH];
        }

        // @@@ Note: don't call this function, it's deprecated. please provide a floken.  
        public HTTPAuthData(ushort port, uint ip, ulong requestId, ulong xboxID, XUIDAndTrust[] users, uint titleID, uint serviceId1, uint serviceId2, uint[,] userPrivileges)
            : this(Floken.None, port, ip, requestId, xboxID, users, titleID, serviceId1, serviceId2, userPrivileges)
        {
        }

        public HTTPAuthData(Floken flowToken, ushort port, uint ip, ulong requestId, ulong xboxID, XUIDAndTrust[] users, uint titleID, uint serviceId1, uint serviceId2, uint[,] userPrivileges)
            : base(port, ip, requestId)
        {
            // Common Code Initialization
            Initialize( xboxID, titleID, flowToken );

            // Fill in the user array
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
                if (xUsers[i].qwUserID != 0)
                {
                    dwNumUsers++;
                }

                // Did the caller specify privileges for this user?
                if (i >= userPrivileges.GetLength(0))
                {
                    // No, zero out the privileges then
                    for ( int j = 0; j < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; j++)
                    {
                        dwUserPrivileges[i,j] = 0;
                    }
                }
                else
                {
                    // Copy in the specified privileges
                    for ( int j = 0; j < userPrivileges.GetLength(1); j++)
                    {
                        dwUserPrivileges[i,j] = userPrivileges[i,j];
                    }
                    for ( int j = userPrivileges.GetLength(1); j < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; j++)
                    {
                        dwUserPrivileges[i,j] = 0;
                    }

                }

            }

            // Initialize the common privileges
            if (dwNumUsers > 0)
            {
                for (int i = 0; i < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; i++)
                {
                    uint mask = 0xFFFFFFFF;

                    for (int j = 0; i < XOn.XONLINE_MAX_LOGON_USERS; j++)
                    {
                        if (xUsers[j].qwUserID == 0)
                        {
                            continue;
                        }
                        mask &= dwUserPrivileges[j,i];
                    }
                    dwPrivileges[i] = mask;
                }
            }

            // Process the supplied services
            SetService( serviceId1 );
            SetService( serviceId2 );

            // Create the alternate title ids
            for( int i = 0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
            {
                dwAltTitleID[i] = 0;
            }

            key = new byte[XOn.XONLINE_KEY_LENGTH];
        }

        // Worker function
        private void Initialize(ulong xboxID, uint titleID, Floken flowtok)
        {
            // @@@ kgoodier This is highly redundant, since we called the base constructor 
            // already. It in turn calls CreateSGInfoData(), which does all of this.  
            // Should clean it up after debugging to verify this hypothesis is true.

            qwXboxID              = xboxID;
            dwTitleID             = titleID;
            wAuthDataSize         = 0;
            wMajorVersion         = 0;
            wMinorVersion         = 0;
            wBuildNumber          = 0;
            wQFENumber            = 0;
            dwTitleVersion        = 0;
            dwTitleRegion         = 0;
            dwConsoleRegion       = 0;
            dwMediaID             = 0;
            wLanguageID           = 0;
            dwAuthDataFlags       = 0;
            wNumPrivileges        = 0;
            wNumDwordServices     = 0;
            fltConsoleTrustRating = 0.0F;
            dwNumUsers            = 0;
            dwPrivileges          = new uint[XOn.XONLINE_NUM_PRIVILEGE_DWORDS];
            dwUserPrivileges      = new uint[XOn.XONLINE_MAX_LOGON_USERS,XOn.XONLINE_NUM_PRIVILEGE_DWORDS];
            dwServiceIds          = new uint[XOn.XONLINE_MAX_DWORD_SERVICEIDS];
            xUsers                = new XUIDAndTrust[XOn.XONLINE_MAX_LOGON_USERS];
            dwAltTitleID          = new uint[XOn.XONLINE_MAX_ALTERNATE_TITLE_ID];
            flowToken             = flowtok;

            // Initialize empty global privileges
            for ( int i = 0; i < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; i++)
            {
                dwPrivileges[i] = 0;

                // Initialize empty user privileges
                for ( int j = 0; j < XOn.XONLINE_MAX_LOGON_USERS; j++)
                {
                    dwUserPrivileges[j,i] = 0;
                }
            }
        }

        // This only sets the privilege when it is within XONLINE_MAX_PRIVILEGE_ID - enforced by casting to byte
        public void SetPrivilege(byte privilegeId)
        {
            int nIndex    = privilegeId / 32;
            int nbitIndex = privilegeId % 32;
            uint mask    = ((uint)1) << nbitIndex;

            // Only incremement the privilege count if he hadn't seen it before
            if ((dwPrivileges[nIndex] & mask) == 0)
            {
                wNumPrivileges++;
            }

            // Set the privilege across all the users.
            dwPrivileges[nIndex] |= mask;

            // Only set per-user privileges if the user is actually present
            // No privileges to be granted to empty slots
            for (int u = 0; u < XOn.XONLINE_MAX_LOGON_USERS; u++)
            {
                if (xUsers[u].qwUserID != 0)
                {
                    dwUserPrivileges[u,nIndex] |= mask;
                }
            }
        }

        // This only sets the for a specific user slot privilege when it is
        // within XONLINE_MAX_PRIVILEGE_ID - enforced by casting to byte
        public void SetUserPrivilege(uint userSlot, byte privilegeId)
        {
            int nIndex    = privilegeId / 32;
            int nbitIndex = privilegeId % 32;
            uint mask    = ((uint)1) << nbitIndex;

            if (userSlot >= XOn.XONLINE_MAX_LOGON_USERS)
            {
                return;
            }

            // Set this privilege for the user
            dwUserPrivileges[userSlot,nIndex] |= mask;

            // If the privilege is present between all the users
            if ((dwPrivileges[nIndex] & mask) != 0)
            {
                // The top level privilege mask has this bit set so
                // de won't have to do any more work
                return;
            }

            // Build the mask of all the bit across all the present users
            for (int u = 0; u < XOn.XONLINE_MAX_LOGON_USERS; u++)
            {
                if (xUsers[u].qwUserID != 0)
                {
                    mask &= dwUserPrivileges[u,nIndex];
                }
            }

            // Finally determine if we should set that bit in the top level
            // privilege bit mask
            if (mask != 0)
            {
                dwPrivileges[nIndex] |= mask;
                wNumPrivileges++;
            }
        }

        // This will set a service id or privlege depending on where it should
        // live in the ticket
        public void SetService( uint ServiceId )
        {
            // Simple No-Op Case
            if (ServiceId == 0)
            {
                return;
            }

            // If the service is within the PRIVILEGE_ID space, set the
            // service via that mechanism
            if (ServiceId < XOn.XONLINE_MAX_PRIVILEGE_ID)
            {
                SetPrivilege( (byte) ServiceId );
                return;
            }

            // Do we have any space left in the extended services location?
            if (wNumDwordServices >= XOn.XONLINE_MAX_DWORD_SERVICEIDS)
            {
                throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_NO_MORE_SERVICES_ERROR, "Too many requested services" );
            }

            // Set the service and keep track of the total
            dwServiceIds[ wNumDwordServices ] = ServiceId;
            wNumDwordServices++;
        }

        public string GetBase64EncodedString()
        {
            return ConstructBase64String();
        }
    }

    [ComVisible(false)]
    [XomPerformanceCounterCategoryAttr( "SGInfo", "XBox Online CLR Auth check component", true )]
    public class SGInfoCounters : XomPerformanceCounterCategory
    {
        [XomPerformanceCounterAttr(
            "Auth requests per second",
            "Auth requests per second",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter AuthRequestsPerSecond;

        [XomPerformanceCounterAttr(
            "Auth requests total",
            "Auth requests total",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter AuthRequestsTotal;

        [XomPerformanceCounterAttr(
            "Retries per second",
            "Retries per second",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RetriesPerSecond;

        [XomPerformanceCounterAttr(
            "Retries total",
            "Retries total",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter RetriesTotal;

        [XomPerformanceCounterAttr(
            "Failed requests per second",
            "Failed requests per second",
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter FailedRequestsPerSecond;

        [XomPerformanceCounterAttr(
            "Failed requests total",
            "Failed requests total",
             PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter FailedRequestsTotal;

        [XomPerformanceCounterAttr(
            "Avg waiting time",
            "Average waiting time spent in auth request",
             PerformanceCounterType.AverageTimer32)]
        public PerformanceCounter AvgWaitingTime;

        [XomPerformanceCounterAttr(
            "Avg waiting time base",
            "Avg waiting time base",
             PerformanceCounterType.AverageBase)]
        public PerformanceCounter AvgWaitingTimeBase;

        static public SGInfoCounters Counters = new SGInfoCounters();
    }


    //
    //  AuthToggle: Wraps the guts of turning on/off SG auth checking by config file.
    //
    [ComVisible(false)]
    public class AuthToggle
    {
        private static bool mGotSetting = false;

        // static toggle saying whether to ignore auth data from SG
        // default to TRUE
        //
        private static bool mVerifyAuthData = true;

        // static constructor to get config settings for XBOS.
        private static void GetAuthToggle()
        {
            string r = Config.GetSetting(Setting.sginfo_verifyAuth);
            if(r != null)
            {
                r = r.ToUpper();
                if( r == "FALSE" || r == "NO" || r == "OFF" )
                {
                    // have to tell EventBuilder to not get SGInfo, or else we'll cause
                    // infinite recursion!
                    EventBuilder.ShowSGInfo = false;
                    Xom.NtEvent( XEvent.Id.MC_SGINFO_IS_OFF,
                        "SG AUTH DATA VERIFICATION HAS BEEN TURNED OFF. This should NEVER happen in production." );

                    mVerifyAuthData = false;
                }
            }
            mGotSetting = true;
        }

        public static bool On
        {
            get
            {
                if(mGotSetting == false)
                {
                    GetAuthToggle();
                }
                return (mVerifyAuthData == true);
            }
        }

        public static bool Off
        {
            get
            {
                if(mGotSetting == false)
                {
                    GetAuthToggle();
                }
                return (mVerifyAuthData == false);
            }
        }

    }

    [ComVisible(false)]
    public class SGInfo
    {
        private enum SgInfoSource
        {
            RealSg,         // From a "real" SG 
            FakeSg,         // From the FakeSgService, i.e. STF test
            HttpAuthData,   // From HTTP headers
            Placeholder,    // No headers, so a bogus local copy
            Local,          // Constructed locally
            Unknown         // Total mystery
        }

        private SgInfoSource _sgInfoSource = SgInfoSource.Unknown;  // Where did this sginfo come from?

        public bool IsSgInfoSourceInternal
        {
            get 
            { 
                return _sgInfoSource != SgInfoSource.RealSg &&
                       _sgInfoSource != SgInfoSource.FakeSg;
            }
        }

        // the following structures are defined in xonline.x for the XSGInfo stuff.
        // they are mirrored here.
        //
        private struct sgMessageHeader
        {
            public ushort _wType;
            public ushort _cbEnt;
        }
        const int sizeMessageHeader = 4;

        private struct sgMessageSpiRequest
        {
            public uint   _dwReqNum;    // request number from requester
            public uint   _ipaZ;        // this is an IN_ADDR with just the "long" part exposed
            public ushort _ipportZ;     // IP port of client on DMZ
        }
        const int sizeMessageSpiRequest = 10;

        // Unused, for reference only. sgprot.cs is a better bet.
//         private struct sgMessageSpiRequest2
//         {
//             public uint   _dwReqNum;    // request number from requester
//             public uint   _ipaZ;        // this is an IN_ADDR with just the "long" part exposed
//             public ushort _ipportZ;     // IP port of client on DMZ
//             public ushort _dwAuthDataVersion; // Maximum supported authdata version
//         }
        const int sizeMessageSpiRequest2 = 12;

        private struct sgMessageSpiResponse
        {
            public uint   _dwReqNum;
            public uint   _ipaZ;
            public ushort _ipportZ;
            public byte   _fNotFound;
        }
        const int sizeMessageSpiResponse = 11;

        protected const int XONLINE_MAX_NUMBER_SERVICE_PER_TICKET = 12;

        protected const int XONLINE_SG_MESSAGE_PORT       = 0xFFFF;
        protected const int XONLINE_SG_REQ_RETRIES        = 4;        // Number of retries. Each retry doubles prevous timeout.
        protected const int XONLINE_SG_REQ_TIMEOUT        = 200000;   // 200 milliseconds timeout for first request, doubled every subsequent request
                                                                      // Net result is 4 requests with timeouts of 200, 400, 800, and 1600 milliseconds
        public const ushort XONLINE_AUTHDATA_VERSION        = 0x02 ;
        public const ushort XONLINE_XENON_AUTHDATA_VERSION  = 0x03 ;
        public const ushort XONLINE_XENON2_AUTHDATA_VERSION = 0x04 ;

        // Not really a good namespace for this number, so we'll set the high bit.
        public const ushort XONLINE_V4V3DIFF_AUTHDATA_VERSION = 0x8004 ;

        const ushort sizeXenonAuthData = 194; // sizeof(XKERB_AD_XENON)
        const ushort sizeXenon2AuthData = 256; // sizeof(XKERB_AD_XENON2)
        const ushort sizeXenon2AuthDataReserved = 16; // sizeof(XKERB_AD_XENON2.abReserved)
        const ushort sizeV4V3DiffAuthData = 64;  // diff fields plus headers

        protected const ushort SGMSG_TYPE_SPIDATA_REQ     = 0x4710;  // CSgMsgSpiReq2
        protected const ushort SGMSG_TYPE_SPIDATA_REQ2    = 0x4716;  // CSgMsgSpiReq2
        protected const ushort SGMSG_TYPE_SPIDATA_REP     = 0x4711;  // CSgMsgSpiRep2

        protected const ushort SGMSG_TYPE_SPIDATA         = 0x4782;  // CSgMsgSpiData in the payload
        protected const ushort SGMSG_TYPE_AUTHDATA        = 0x4783;  // AuthData in the payload

        //  the following fields are in the SG Info structure. (XKERB_AD_XENON)
        //

        protected ushort    wAuthDataVersion;
        protected ushort    wAuthDataSize;        // Size of this struct in bytes

        // XBOX_LIBRARY_VERSION     clientVersion;
        protected ushort    wMajorVersion;
        protected ushort    wMinorVersion;
        protected ushort    wBuildNumber;
        protected ushort    wQFENumber;
        //

        protected uint      dwTitleID;
        protected uint      dwTitleVersion;
        protected uint      dwTitleRegion;
        protected uint      dwConsoleRegion;
        protected uint      dwMediaID;
        protected ushort    wLanguageID;

        // authdata flags
        public const uint XONLINE_AUTHDATA_FLAGS_ISXENON_MASK      = 0x01;  // Deprecated!
        public const uint XONLINE_AUTHDATA_FLAGS_ISXENONBACKCOMPAT = 0x02;
        public const uint XONLINE_AUTHDATA_FLAGS_ISDEVKIT          = 0x04;
        public const uint XONLINE_AUTHDATA_FLAGS_ISTESTKIT         = 0x08;
        public const uint XONLINE_AUTHDATA_FLAGS_ISBETAMACHINE     = 0x10;
        public const uint XONLINE_AUTHDATA_FLAGS_ISLIMITEDMACHINE  = 0x20;

        protected uint      dwAuthDataFlags;

        protected ushort    wNumPrivileges;
        protected uint[]    dwPrivileges;
        protected uint[,]   dwUserPrivileges;

        protected ulong     qwXboxID;
        protected float     fltConsoleTrustRating;

        //List of alternate title IDs
        //DWORD dwAltTitleID[XONLINE_MAX_ALTERNATE_TITLE_ID]
        protected uint[]    dwAltTitleID;

        // The flowtoken in v4 tickets
        protected Floken    flowToken;

        // Key used for signing data within a session
        protected byte[]    key;

        // The high 16 bits of dwUserFlags should come from the UODB User Table.

        protected XUIDAndTrust[]   xUsers;
        protected uint             dwNumUsers;

        // user guest range
        public const ulong XONLINE_GUEST_XUID_START                = 0x0040000000000000;
        public const ulong XONLINE_GUEST_XUID_END                  = 0x004fffffffffffff;


        protected uint     dwNumServices;
        protected ushort   wNumDwordServices;

        //DWORD dwServiceID[XONLINE_MAX_NUMBER_SERVICE_PER_TICKET];
        protected uint[]   dwServiceIds;
        //

        // the rest of the spidata structure (CSgMsgSpiData)

        protected ushort  _ipportI;                   // IP port of the client on the Internet
        protected uint    _ipaI;                      // IP address of the client on the Internet
        protected byte[]  _sgaddr;                    // SGADDR of the client
        protected ushort  _wVersionKeyEx;             // KeyEx version of the client
        protected ushort  _wFlagsKeyEx;               // Flags sent in KeyEx initiator
        protected ulong   _liNonce;                   // A random nonce associated with this session
        protected ulong   _liTimeInit;                // FILETIME marking session initiation
        protected uint    _fCs;                       // TRUE if SG is providing connection services

        // size of the spidata structure
        protected const int sizeSpiData = 54;


        // the following is the STATIC request number.  it is initialized to 0, and
        // should only be used with the Interlocked.Increment protection
        //
        protected static int staticRequestNumber = 0;

        // the instance reqnum, set when a request is first made.
        protected int thisRequestNumber;

        // config settings
        //
        protected static int _maxRetries;
        protected static int _sgTimeout;
        protected static bool _verifyTestTitleVersion;
        protected static bool _useOldProtocol;
        protected static int _supportedHttpAuthDataVersion;

        // SG ip
        protected IPAddress _srcIP;
        protected ushort    _srcPort;


        public static SGInfo Current
        {
            get
            {
                if (AuthToggle.Off)
                    return null;

                SGInfo sg = null;
                if (HttpContextAdapter.Current != null)
                {
                    sg = (SGInfo)HttpContextAdapter.Current.Items["SGInfo"];
                }

                if (sg == null)
                {
                    sg = new SGInfo();
                    if (HttpContextAdapter.Current != null)
                    {
                        HttpContextAdapter.Current.Items["SGInfo"] = sg;
                    }
                }

                return sg;
            }
        }

        // Toggle forceful retrieval of SGInfo for a flow token
        public static bool RetrieveSgInfoForFlowToken { get; set; }

        public static bool IsCached
        {
            get 
            {
                try
                {
                    return IsCachedInContext(HttpContextAdapter.Current);
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        public static bool IsAvailable
        {
            get
            {
                try 
                {
                    return IsAvailableInContext(HttpContextAdapter.Current);
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        public static bool IsCachedInContext(HttpContext ctx)
        {
            return IsCachedInContext(new HttpContextAdapter(ctx));
        }

        public static bool IsCachedInContext(HttpContextAdapter ctx)
        {
            try
            {
                if (ctx == null)
                {
                    return false;
                }
                return ctx.Items["SGInfo"] != null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static bool IsAvailableInContext(HttpContext ctx)
        {
            return IsAvailableInContext(new HttpContextAdapter(ctx));
        }

        public static bool IsAvailableInContext(HttpContextAdapter ctx)
        {
            if (ctx == null)
            {
                return false;
            }

            if (IsCachedInContext(ctx))
            {
                return true;
            }

            // If request definitely came from an SG, say yes. If request did not come 
            // from an SG and there is httpauthdata available, say yes. Otherwise say no. 
            //
            // What matters is we get close to the right answer.

            try 
            {
                if (ctx.Request == null)
                {
                    return false;
                }

                // Need to be an internal interface for HttpAuthData to be valid.
                if (CallSource.Get(ctx) != null)
                {
                    string viface = CallSource.Get(ctx);
                    if (viface != VirtualInterface.None)
                    {
                        IVirtualInterfaceInfo viinfo = Config.GetVirtualInterface(viface);
                        // Interface configured for SG SGInfo or HttpAuthData SGInfo?
                        if (null != viinfo && !viinfo.NeedSGInfo)
                        {
                            // SGInfo is available if header is present, otherwise no
                            return (null != ctx.Request.Headers[XHttpHdr.HTTPAUTHDATA]);
                        }
                    }
                }

                // Looks like a real SG. So let's check the source IP/port with known 
                // SG client ranges.
                //
                // @@@ Treat Unknown as yes or no? basically means no httpcontext (not 
                // true here), no interface info (errr), or from an STF test. I think 
                // we should go with yes.
                //
                SGAddressValidator.Answer ans = SGAddressValidator.Check(ctx);
                switch (ans)
                {
                case SGAddressValidator.Answer.Yes:
                case SGAddressValidator.Answer.Unknown:
                    return true;
                case SGAddressValidator.Answer.No:
                    return false;
                default:
                    return false;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static LockFreeStack<SGSocket> _socketPool = new LockFreeStack<SGSocket>();

        class SGSocket
        {
            public NativeSocket _socket;
            public byte[] _buffer;

            public SGSocket(AddressFamily addressFamily, SocketType socketType, ProtocolType protocolType, int cbBuffer)
            {
                _socket = new NativeSocket(addressFamily, socketType, protocolType);
                _buffer = new byte[cbBuffer];
            }
        }

        static SGInfo()
        {
            // load config settings
            Config.SettingChange += new SettingChangeEventHandler(SettingChangeEventHandler);

            _maxRetries = Config.GetIntSetting(Setting.sginfo_maxRetries);
            _sgTimeout = Config.GetIntSetting(Setting.sginfo_timeout);
            _verifyTestTitleVersion = Config.GetBoolSetting(Setting.sginfo_verifyTestTitleVersion);

            try
            {
                _useOldProtocol = Config.GetBoolSetting(Setting.sginfo_useOldProtocol);
            }
            catch (Exception)
            {
                _useOldProtocol = true;
            }

            try
            {
                // Basically just a chicken switch
                _supportedHttpAuthDataVersion = Config.GetIntSetting(Setting.sginfo_supportedHttpAuthDataVersion);
            }
            catch (Exception)
            {
                _supportedHttpAuthDataVersion = XONLINE_XENON_AUTHDATA_VERSION;  // v3
            }

            try
            {
                RetrieveSgInfoForFlowToken = Config.GetBoolSetting(Setting.sginfo_retrieveForFlowToken);
            }
            catch (Exception)
            {
                RetrieveSgInfoForFlowToken = false;
            }
        }

        private static void SettingChangeEventHandler(object sender, SettingChangeEventArgs args)
        {
            string valueNew = args.ValueNew.ToLower();

            if (args.Setting == Setting.sginfo_maxRetries)
            {
                _maxRetries = Int32.Parse(valueNew);
            }
            else if (args.Setting == Setting.sginfo_timeout)
            {
                _sgTimeout = Int32.Parse(valueNew);
            }
            else if (args.Setting == Setting.sginfo_verifyTestTitleVersion)
            {
                _verifyTestTitleVersion = (valueNew == "1" || valueNew == "yes" || valueNew == "true" || valueNew == "on");
            }
            else if (args.Setting == Setting.sginfo_useOldProtocol)
            {
                _useOldProtocol = (valueNew == "1" || valueNew == "yes" || valueNew == "true" || valueNew == "on");
            }
            else if (args.Setting == Setting.sginfo_supportedHttpAuthDataVersion)
            {
                _supportedHttpAuthDataVersion = Int32.Parse(valueNew);
            }
            else if (args.Setting == Setting.sginfo_retrieveForFlowToken)
            {
                RetrieveSgInfoForFlowToken = (valueNew == "1" || valueNew == "yes" || valueNew == "true" || valueNew == "on");
            }
        }


        // This is a special constructor for HTTPAuthData construction
        public SGInfo(ushort port, uint ip, ulong requestId)
        {
            _sgInfoSource = SgInfoSource.Local;
            CreateSGInfoData(port, ip, requestId);
        }

        /// <summary>
        /// The default constructor will create a new SGInfo with all the current information from
        /// the security gateway.
        /// </summary>
        public SGInfo()
            : this(HttpContextAdapter.Current)
        {
        }

        public SGInfo(HttpContext ctx)
            : this(new HttpContextAdapter(ctx))
        {
        }

        public SGInfo(string sIPPort)
        {
            int colon = sIPPort.IndexOf(':');
            if (colon == -1)
            {
                throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_VERIFICATION_ERROR_1, "SGIPPort invalid: " + sIPPort);
            }
            _srcIP = IPAddress.Parse(sIPPort.Substring(0,colon));
            _srcPort = (ushort)IPAddress.HostToNetworkOrder((short)Convert.ToUInt16(sIPPort.Substring(colon + 1)));

            GetInfoFromSG();
        }

        public SGInfo(IPAddress ipAddr, ushort wPort)
        {
            _srcIP = ipAddr;
            _srcPort = (ushort)IPAddress.HostToNetworkOrder((short)wPort);

            GetInfoFromSG();
        }

        public SGInfo(HttpContextAdapter ctx)
        {
            // Useful for local testing without an HttpContext.
            if (ctx == null)
            {
                return;
            }

            string httpAuthData = ctx.Request.Headers[XHttpHdr.HTTPAUTHDATA];
            string viface = VirtualInterface.None;
            bool fGetSGInfo = true;

            if (CallSource.Get(ctx) != null)
            {
                viface = CallSource.Get(ctx);
            }

            string sgIPPort = ctx.Request.Headers[XHttpHdr.SGIPPORT];
            if (sgIPPort != null)
            {
                // The UDP adaptor adds this header so the front door attempts to talk back to the
                // correct IP and port.
                // XrlScan also adds this header, because the GetServerVariables() call below
                // is incredibly expensive (for reasons beyond our understanding...)
                Xom.Trace(XomAreaName.sginfotrace, LogLevel.L_LOW, "SGIPPort header detected, value: " + sgIPPort + " (note port value is in network order)");
                // USe the last index because the address could be an IPv6 addr if running on xblob.
                int colon = sgIPPort.LastIndexOf(':');
                if (colon == -1)
                {
                    throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_VERIFICATION_ERROR_1, "SGIPPort invalid: " + sgIPPort);
                }
                _srcIP = IPAddress.Parse(sgIPPort.Substring(0,colon));
                _srcPort = (ushort)IPAddress.HostToNetworkOrder((short)Convert.ToUInt16(sgIPPort.Substring(colon + 1)));
            }
            else
            {
                _srcIP = ctx.Request.RemoteEP.Address;
                _srcPort = (ushort)IPAddress.HostToNetworkOrder((short)ctx.Request.RemoteEP.Port);
            }

            if (viface != VirtualInterface.None)
            {
                IVirtualInterfaceInfo viinfo = Config.GetVirtualInterface(viface);
                if (null != viinfo)
                {
                    if (!viinfo.NeedSGInfo)
                    {
                        fGetSGInfo = false;
                    }
                }

            }

            if (fGetSGInfo)
            {
                GetInfoFromSG();

                // check this after getting the SGInfo, because we log out the info on the error.
                if (httpAuthData != null)
                {
                    throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_VERIFICATION_ERROR_2, "SGInfo: This SG("+_srcIP+") tried to send us fake HTTP AuthData: " + ToString());
                }
            }
            else
            {
                GetInfoFromHttp(httpAuthData);
            }
        }

        protected void GetInfoFromSG()
        {
            // Determine source. This class stores _srcPort in network order, but 
            // SGAddressValidator requires host order.
            SGAddressValidator.Answer ans = SGAddressValidator.Check(
                _srcIP, 
                (ushort)IPAddress.NetworkToHostOrder((short)_srcPort));
            switch (ans)
            {
            case SGAddressValidator.Answer.Yes:
                _sgInfoSource = SgInfoSource.RealSg;
                break;
            case SGAddressValidator.Answer.Unknown:
            case SGAddressValidator.Answer.No:
            default:
                // with HttpContext, SGAddressValidator would report "unknown" for the 
                // fakesg (test) case. but since we're only giving it an ip address, it 
                // can't make this determination and so only returns yes/no. Thus we have 
                // to assume "no" means FakeSg, even though it could be wrong. :(
                _sgInfoSource = SgInfoSource.FakeSg;
                break;
            }

            BinaryReader sgInfo = null;
            XomRequestTimeElapsed timeElapsed = new XomRequestTimeElapsed();
            SGSocket sgsock;
            byte[] sgRequest;
            byte[] sgResponse = null;
            bool haveData = false;
            int recBytes = 0;
            bool fRetry = true;


            lRetry:

            try
            {
                SGInfoCounters.Counters.AuthRequestsPerSecond.Increment();
                SGInfoCounters.Counters.AuthRequestsTotal.Increment();

                Xom.Trace(XomAreaName.sginfotrace, LogLevel.L_LOW, "Requesting auth data from security gateway for user at "
                    + _srcIP.ToString() + ":" + _srcPort + "..." );

                sgsock = _socketPool.Pop();

                if (sgsock == null)
                {
                    sgsock = new SGSocket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp, 1500);
                    // removed:  is this important here?
                    // sock.Blocking = false;
                    IPEndPoint epLocal = new IPEndPoint(IPAddress.Any, 0);
                    sgsock._socket.Bind(epLocal);
                }

                // build SG request.
                sgRequest = BuildRequest(_srcIP, _srcPort);

                IPEndPoint SgMsgPort = new IPEndPoint(_srcIP, XONLINE_SG_MESSAGE_PORT);

                try
                {
                    IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);

                    // first clear any remaining traffic sitting on this old socket.
                    while (sgsock._socket.Select(0, SelectMode.SelectRead))
                    {
                        sgsock._socket.ReceiveFrom(sgsock._buffer, ref ep);
                    }

                    for(int i=0; i < _maxRetries; i++ )
                    {
                        //send the request
                        sgsock._socket.SendTo(sgRequest, SgMsgPort);

                        if(sgsock._socket.Select(_sgTimeout * 1000 * (1 << i), SelectMode.SelectRead))
                        {
                            sgResponse = sgsock._buffer;

                            recBytes = sgsock._socket.ReceiveFrom(sgResponse, ref ep);

                            if(sgResponse != null && recBytes > 0)
                            {
                                sgInfo = new BinaryReader(new MemoryStream(sgResponse));

                                // we've succeeded in getting results if we're here.
                                // see if they're meaningful.
                                haveData = VerifyResponse(sgInfo, true);

                                if (haveData)
                                {
                                    break;
                                }
                                else
                                {
                                    haveData = false;
                                    sgInfo = null;
                                    sgResponse = null;
                                    recBytes = 0;
                                }
                            }
                        }

                        SGInfoCounters.Counters.RetriesPerSecond.Increment();
                        SGInfoCounters.Counters.RetriesTotal.Increment();
                    }

                    _socketPool.Push(sgsock);
                }
                catch(Exception e)
                {
                    sgsock._socket.Shutdown(SocketShutdown.Both);
                    sgsock._socket.Close();
                    sgsock._socket = null;
                    sgsock._buffer = null;
                    sgsock = null;

                    if (fRetry == false)
                    {
                        throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_SG_COMMUNICATION_ERROR, "SG("+_srcIP+"): " + e);
                    }
                    else
                    {
                        fRetry = false;
                        goto lRetry;
                    }
                }

                if(sgResponse != null && recBytes > 0)
                {
                    // @@@ kgoodier Why are we doing this twice?!

                    sgInfo = new BinaryReader(new MemoryStream(sgResponse));

                    // we've succeeded in getting results if we're here.
                    // see if they're meaningful.
                    haveData = VerifyResponse(sgInfo, true);
                }
                else
                {
                    // @@@ kgoodier better event here - maybe print out the received 
                    // response and/or received req num
                    throw new ExceptionWithEventId(XEvent.Id.COMMON_COMM_31, "SGInfo: Can't talk to SG("+_srcIP+"). Timed out after " + _maxRetries
                        + " attempts! (req #" + thisRequestNumber + "). Using old protocol: " + _useOldProtocol);

                    // @@@ if this happens too often and _useOldProtocol=false, maybe fall 
                    // back to using the old protocol?
                }

                // make sure we have valid data.
                if (haveData == false)
                {
                    throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_SG_COMMUNICATION_ERROR_1, "SGInfo: can't successfully contact SG("+_srcIP
                        + ") for auth data. Using old protocol: " + _useOldProtocol);
                }

                ReadSgInfo(sgInfo, false);
            }
            catch(Exception)
            {
                SGInfoCounters.Counters.FailedRequestsPerSecond.Increment();
                SGInfoCounters.Counters.FailedRequestsTotal.Increment();

                throw;
            }
            finally
            {
                long elapsed = timeElapsed.TimeElapsed;

                SGInfoCounters.Counters.AvgWaitingTime.IncrementBy(elapsed);
                SGInfoCounters.Counters.AvgWaitingTimeBase.Increment();
            }
        }

        protected void GetInfoFromHttp(string httpAuthData)
        {
            BinaryReader sgInfo = null;

            if (httpAuthData == null)
            {
                _sgInfoSource = SgInfoSource.Placeholder;
                // This is a datacenter call, but the header is missing, so create a placeholder
                // @@@ kgoodier WHY ARE WE DOING THIS?!
                CreateSGInfoData(_srcPort, 0, 0);
            }
            else
            {
                _sgInfoSource = SgInfoSource.HttpAuthData;

                byte[] httpBytes = Convert.FromBase64String(httpAuthData);
                sgInfo = new BinaryReader(new MemoryStream(httpBytes));

                ushort version = sgInfo.ReadUInt16();
                if (version == SGMSG_TYPE_SPIDATA_REP)
                {
                    // auth data from an SG, treat it like normal sg information
                    sgInfo.BaseStream.Seek(0, SeekOrigin.Begin);

                    VerifyResponse(sgInfo, false);
                    ReadSgInfo(sgInfo, false);
                }
                else if (version == HTTPAuthData.HTTP_HEADER_AUTH_DATA_VERSION)
                {
                    _ipportI         = sgInfo.ReadUInt16();
                    _ipaI            = sgInfo.ReadUInt32();
                    _sgaddr          = null;
                    _wVersionKeyEx   = 0;
                    _wFlagsKeyEx     = 0;
                    _liNonce         = sgInfo.ReadUInt64();
                    _liTimeInit      = (ulong)DateTime.Now.Ticks;
                    _fCs             = 0;

                    ReadSgInfo(sgInfo, true);

                    // More bytes? Maybe there's a diff structure here
                    if (_supportedHttpAuthDataVersion > XONLINE_XENON_AUTHDATA_VERSION)
                    {
                        ushort wDiffVersion;
                        long bytesRemaining = sgInfo.BaseStream.Length - sgInfo.BaseStream.Position;
                        if (bytesRemaining > 2)
                        {
                            wDiffVersion = sgInfo.ReadUInt16();
                            if (wDiffVersion == XONLINE_V4V3DIFF_AUTHDATA_VERSION)
                            {
                                ReadAuthDataV4V3Diff(sgInfo);
                            }
                        }
                        // Ignore any unknown versions
                    }
                }
                else
                {
                    throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_BAD_HTTP_AUTHDATA, "SGInfo: HTTP AuthData has bad version: " + version.ToString() );
                }
            }
        }

        // This is a special constructor for HTTPAuthData construction
        public void CreateSGInfoData(ushort port, uint ip, ulong requestId)
        {
            wAuthDataVersion      = XONLINE_XENON2_AUTHDATA_VERSION;
            _ipportI              = port;
            _ipaI                 = ip;
            _liNonce              = requestId;

            _sgaddr               = null;
            _wVersionKeyEx        = 0;
            _wFlagsKeyEx          = 0;
            _liTimeInit           = (ulong)DateTime.Now.Ticks;
            _fCs                  = 0;

            wMajorVersion         = 0;
            wMinorVersion         = 0;
            wBuildNumber          = 0;
            wQFENumber            = 0;
            dwTitleID             = 0;
            dwTitleVersion        = 0;
            dwTitleRegion         = 0;
            dwConsoleRegion       = 0;
            dwMediaID             = 0;
            wLanguageID           = 0;
            dwAuthDataFlags       = 0;

            wNumPrivileges        = 0;
            dwPrivileges          = new uint[XOn.XONLINE_NUM_PRIVILEGE_DWORDS];
            dwUserPrivileges      = new uint[XOn.XONLINE_MAX_LOGON_USERS,XOn.XONLINE_NUM_PRIVILEGE_DWORDS];

            wNumDwordServices     = 0;
            dwServiceIds          = new uint[XOn.XONLINE_MAX_DWORD_SERVICEIDS];

            qwXboxID              = 0;
            fltConsoleTrustRating = 0.0F;

            // users (XUIDAndTrust)
            xUsers                = new XUIDAndTrust[XOn.XONLINE_MAX_LOGON_USERS];
            dwNumUsers            = 0;

            dwAltTitleID          = new uint[XOn.XONLINE_MAX_ALTERNATE_TITLE_ID];

            // Fill in the empty users
            for( int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                xUsers[i] = new XUIDAndTrust(0, 0, 0.0F);
            }

            // Explicitly set the privileges to be cleared
            for ( int i = 0; i < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; i++)
            {
                dwPrivileges[i] = 0;
                for ( int u = 0; u < XOn.XONLINE_MAX_LOGON_USERS; u++ )
                {
                    dwUserPrivileges[u,i] = 0;
                }
            }

            // Create the alternate title ids
            for( int i = 0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
            {
                dwAltTitleID[i] = 0;
            }

            key = new byte[XOn.XONLINE_KEY_LENGTH];
        }

#region Serializers / deserializers
        // {{{

        private void ReadSgInfo(BinaryReader reader, bool onlyAuthData)
        {
            sgMessageHeader authHdr;
            authHdr._wType = SGMSG_TYPE_AUTHDATA;
            authHdr._cbEnt = 0;

            // if we're getting more than authdata then get ready to read the spi data.
            if (!onlyAuthData)
            {
                _ipportI         = reader.ReadUInt16();
                _ipaI            = reader.ReadUInt32();
                _sgaddr          = reader.ReadBytes(20);
                _wVersionKeyEx   = reader.ReadUInt16();
                _wFlagsKeyEx     = reader.ReadUInt16();
                _liNonce         = reader.ReadUInt64();
                _liTimeInit      = reader.ReadUInt64();
                _fCs             = reader.ReadUInt32();

                // read the spi header.
                authHdr._wType   = reader.ReadUInt16();
                authHdr._cbEnt   = reader.ReadUInt16();
            }

            wAuthDataVersion = reader.ReadUInt16();
            if ( wAuthDataVersion == XONLINE_XENON2_AUTHDATA_VERSION )
            {
                ReadXenonV2SgInfo( reader, authHdr, onlyAuthData );
            }
            else if ( wAuthDataVersion == XONLINE_XENON_AUTHDATA_VERSION )
            {
                ReadXenonSgInfo( reader, authHdr, onlyAuthData );
            }
            else if ( wAuthDataVersion == XONLINE_AUTHDATA_VERSION )
            {
                ReadV2SgInfo( reader, authHdr, onlyAuthData );
            }
            else
            {
                throw new ExceptionWithEventId(
                    XEvent.Id.AUTHDATA_BAD_SG_AUTHDATA,
                    "SGInfo: Auth data from SG("+_srcIP+") version ("
                    + wAuthDataVersion + ") is incorrect!"
                    );
            }

        }

        private void ReadXenonSgInfo(BinaryReader reader, sgMessageHeader authHdr, bool onlyAuthData)
        {

            wAuthDataSize         = reader.ReadUInt16();
            wMajorVersion         = reader.ReadUInt16();
            wMinorVersion         = reader.ReadUInt16();
            wBuildNumber          = reader.ReadUInt16();
            wQFENumber            = reader.ReadUInt16();
            dwTitleID             = reader.ReadUInt32();
            dwTitleVersion        = reader.ReadUInt32();
            dwTitleRegion         = reader.ReadUInt32();
            dwConsoleRegion       = reader.ReadUInt32();
            dwMediaID             = reader.ReadUInt32();
            wLanguageID           = reader.ReadUInt16();
            dwAuthDataFlags       = reader.ReadUInt32();
            wNumPrivileges        = reader.ReadUInt16();

            dwNumUsers            = 0;
            fltConsoleTrustRating = 0.0F;
            dwPrivileges          = new uint[XOn.XONLINE_NUM_PRIVILEGE_DWORDS];
            dwUserPrivileges      = new uint[XOn.XONLINE_MAX_LOGON_USERS,XOn.XONLINE_NUM_PRIVILEGE_DWORDS];
            xUsers                = new XUIDAndTrust[XOn.XONLINE_MAX_LOGON_USERS];
            dwServiceIds          = new uint[XOn.XONLINE_MAX_DWORD_SERVICEIDS];
            dwAltTitleID          = new uint[XOn.XONLINE_MAX_ALTERNATE_TITLE_ID];

            // read in the privileges
            for( int i = 0; i < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; i++ )
            {
                dwPrivileges[i] = reader.ReadUInt32();
            }

            // read Xbox puid
            qwXboxID = reader.ReadUInt64();

            // read users (XUIDAndTrust)
            for( int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                xUsers[i] = new XUIDAndTrust(reader.ReadUInt64(), reader.ReadUInt32(), 0.0F);

                if (xUsers[i].qwUserID == 0)
                {
                    continue;
                }
                dwNumUsers++;

                // Make a per-user privilege table
                for ( int j = 0; j < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; j++)
                {
                    dwUserPrivileges[i,j] = dwPrivileges[j];
                }
            }
            Xom.Trace(
                XomAreaName.sginfotrace,
                LogLevel.L_NORMAL,
                string.Format(
                    "Users:({0},{1},{2},{3})",
                    xUsers[0].qwUserID,
                    xUsers[1].qwUserID,
                    xUsers[2].qwUserID,
                    xUsers[3].qwUserID
                    )
                );

            // read user trust factors.
            for( int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                // set the user trust factor.
                xUsers[i].userTrust = reader.ReadSingle();
            }

            // read the number of extended services. Should we throw something
            // if we get more than XONLINE_MAX_DWORD_SERVICEIDS here?
            wNumDwordServices = reader.ReadUInt16();

            // read DWORD service ids
            for( int i = 0; i < XOn.XONLINE_MAX_DWORD_SERVICEIDS; i++ )
            {
                uint serviceID = reader.ReadUInt32();
                if ( serviceID != 0 )
                {
                    dwServiceIds[dwNumServices++] = serviceID;
                }
            }

            // Calculate the total number of services present
            dwNumServices = (uint)(wNumPrivileges + wNumDwordServices);

            // read alternate title IDs
            for( int i = 0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
            {
                dwAltTitleID[i] = reader.ReadUInt32();
            }

            // read ticket key
            key = reader.ReadBytes((int)XOn.XONLINE_KEY_LENGTH);
        }

        private void ReadXenonV2SgInfo(BinaryReader reader, sgMessageHeader authHdr, bool onlyAuthData)
        {

            wAuthDataSize         = reader.ReadUInt16();
            wMajorVersion         = reader.ReadUInt16();
            wMinorVersion         = reader.ReadUInt16();
            wBuildNumber          = reader.ReadUInt16();
            wQFENumber            = reader.ReadUInt16();
            dwAuthDataFlags       = reader.ReadUInt32();
            qwXboxID              = reader.ReadUInt64();
            fltConsoleTrustRating = reader.ReadSingle();
            dwTitleID             = reader.ReadUInt32();
            dwTitleVersion        = reader.ReadUInt32();
            dwTitleRegion         = reader.ReadUInt32();
            dwConsoleRegion       = reader.ReadUInt32();
            dwMediaID             = reader.ReadUInt32();
            wLanguageID           = reader.ReadUInt16();
            wNumDwordServices     = reader.ReadUInt16();
            dwServiceIds          = new uint[XOn.XONLINE_MAX_DWORD_SERVICEIDS];
            dwAltTitleID          = new uint[XOn.XONLINE_MAX_ALTERNATE_TITLE_ID];
            xUsers                = new XUIDAndTrust[XOn.XONLINE_MAX_LOGON_USERS];
            dwNumUsers            = 0;
            dwPrivileges          = new uint[XOn.XONLINE_NUM_PRIVILEGE_DWORDS];
            dwUserPrivileges      = new uint[XOn.XONLINE_MAX_LOGON_USERS,XOn.XONLINE_NUM_PRIVILEGE_DWORDS];

            int i, j;

            // read DWORD service ids
            for( i = 0; i < XOn.XONLINE_MAX_DWORD_SERVICEIDS; i++ )
            {
                uint serviceID = reader.ReadUInt32();
                if ( serviceID != 0 )
                {
                    dwServiceIds[dwNumServices++] = serviceID;
                }
            }

            // read users (XUIDAndTrust)
            for( i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                xUsers[i] = new XUIDAndTrust(reader.ReadUInt64(), reader.ReadUInt32(), 0.0F);
                if (xUsers[i].qwUserID != 0)
                {
                    dwNumUsers++;
                }
            }
            Xom.Trace(
                XomAreaName.sginfotrace,
                LogLevel.L_NORMAL,
                string.Format(
                    "Users:({0},{1},{2},{3})",
                    xUsers[0].qwUserID,
                    xUsers[1].qwUserID,
                    xUsers[2].qwUserID,
                    xUsers[3].qwUserID
                    )
                );

            // read user trust factors.
            for( i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                // set the user trust factor.
                xUsers[i].userTrust = reader.ReadSingle();
            }

            // Read in privileges
            for( i = 0; i < XOn.XONLINE_NUM_BASE_SERVICES_DWORDS; i++ )
            {
                dwPrivileges[i] = reader.ReadUInt32();
            }

            // Read in machine privileges
            dwPrivileges[XOn.XONLINE_NUM_BASE_SERVICES_DWORDS] = reader.ReadUInt32();

            // Read in per-user privileges
            for ( i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                for ( j = XOn.XONLINE_NUM_COMMON_PRIVILEGES_DWORDS;
                      j < XOn.XONLINE_NUM_PRIVILEGE_DWORDS;
                      j++ )
                {
                    dwUserPrivileges[i,j] = reader.ReadUInt32();
                }

                // Was there a user present in this slot?
                if (xUsers[i].qwUserID == 0)
                {
                    continue;
                }

                // Since there is a user at this slot, copy in the base services and
                // machine privileges for this user.
                for ( j = 0;
                      j < XOn.XONLINE_NUM_COMMON_PRIVILEGES_DWORDS;
                      j++ )
                {
                    dwUserPrivileges[i,j] = dwPrivileges[j];
                }
            }

            // Are there users present?
            if (dwNumUsers > 0)
            {
                // Yes. Figure out what the least common demonimator for the
                // per-user privileges are
                for ( j = XOn.XONLINE_NUM_COMMON_PRIVILEGES_DWORDS;
                      j < XOn.XONLINE_NUM_PRIVILEGE_DWORDS;
                      j++ )
                {
                    uint mask = 0xFFFFFFFF;
                    for ( i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
                    {
                        if (xUsers[i].qwUserID == 0)
                        {
                            continue;
                        }
                        mask &= dwUserPrivileges[i,j];
                    }
                    dwPrivileges[j] = mask;
                }
            }

            // Finally, count how many privileges are set
            wNumPrivileges = 0;
            for ( i = 0; i < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; i++ )
            {
                uint mask = dwPrivileges[i];

                while (mask != 0)
                {
                    mask &= (mask -1);
                    wNumPrivileges++;
                }
            }

            dwNumServices = (uint)(wNumPrivileges + wNumDwordServices);

            // read alternate title IDs
            for( i = 0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
            {
                dwAltTitleID[i] = reader.ReadUInt32();
            }

            flowToken = new Floken(reader);

            // Throw away this info for now
            reader.ReadBytes( sizeXenon2AuthDataReserved );

            // read ticket key
            key = reader.ReadBytes((int)XOn.XONLINE_KEY_LENGTH);
        }

        private void ReadV2SgInfo(BinaryReader reader, sgMessageHeader authHdr, bool onlyAuthData)
        {

            wAuthDataSize         = reader.ReadUInt16();
            wMajorVersion         = reader.ReadUInt16();
            wMinorVersion         = reader.ReadUInt16();
            wBuildNumber          = reader.ReadUInt16();
            wQFENumber            = reader.ReadUInt16();
            dwTitleID             = reader.ReadUInt32();
            dwTitleVersion        = reader.ReadUInt32();
            dwTitleRegion         = reader.ReadUInt32();
            qwXboxID              = reader.ReadUInt64();
            wNumPrivileges        = 0;
            dwNumUsers            = 0;
            fltConsoleTrustRating = 0.0F;
            dwPrivileges          = new uint[XOn.XONLINE_NUM_PRIVILEGE_DWORDS];
            dwUserPrivileges      = new uint[XOn.XONLINE_MAX_LOGON_USERS,XOn.XONLINE_NUM_PRIVILEGE_DWORDS];
            xUsers                = new XUIDAndTrust[XOn.XONLINE_MAX_LOGON_USERS];
            dwServiceIds          = new uint[XOn.XONLINE_MAX_DWORD_SERVICEIDS];
            dwAltTitleID          = new uint[XOn.XONLINE_MAX_ALTERNATE_TITLE_ID];


            // read users (XUIDAndTrust)
            for( int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                xUsers[i] = new XUIDAndTrust(reader.ReadUInt64(), reader.ReadUInt32(), 0.0F);
                if (xUsers[i].qwUserID != 0)
                {
                    dwNumUsers++;
                }
            }
            Xom.Trace(
                XomAreaName.sginfotrace,
                LogLevel.L_NORMAL,
                string.Format(
                    "Users:({0},{1},{2},{3})",
                    xUsers[0].qwUserID,
                    xUsers[1].qwUserID,
                    xUsers[2].qwUserID,
                    xUsers[3].qwUserID
                    )
                );

            // read services
            dwNumServices = reader.ReadUInt32();
            for( int i = 0; i < XONLINE_MAX_NUMBER_SERVICE_PER_TICKET; i++ )
            {
                dwServiceIds[i]  = reader.ReadUInt32();
            }

            //  read additional auth data information for later auth data structures.
            if ( authHdr._wType  == SGMSG_TYPE_AUTHDATA )
            {
                // read user truct factors.
                for( int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
                {
                    // set the user trust factor.
                    xUsers[i].userTrust = reader.ReadSingle();
                }

                // read alternate title IDs
                for( int i = 0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
                {
                    dwAltTitleID[i] = reader.ReadUInt32();
                }

                // read ticket key
                key = reader.ReadBytes((int)XOn.XONLINE_KEY_LENGTH);
            }
            else
            {
                for( int i = 0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++ )
                {
                    dwAltTitleID[i] = 0;
                }
                key = new byte[XOn.XONLINE_KEY_LENGTH];
            }

            // dummy data from v3 privs
            for ( int i = 0; i < XOn.XONLINE_NUM_PRIVILEGE_DWORDS; i++)
            {
                dwPrivileges[i] = 0;
                for ( int u = 0; u < XOn.XONLINE_MAX_LOGON_USERS; u++ )
                {
                    dwUserPrivileges[u,i] = 0;
                }
            }
        }

        private void ReadAuthDataV4V3Diff(BinaryReader reader)
        {
            // Note: see WriteAuthDataV4V3Diff for layout description.

            ushort wDiffSize;

            wDiffSize = reader.ReadUInt16();
            if (wDiffSize != sizeV4V3DiffAuthData)
            {
                throw new ExceptionWithEventId(
                    XEvent.Id.AUTHDATA_BAD_SG_AUTHDATA,
                    "SGInfo: Auth data from SG("+_srcIP+") version ("
                    + wAuthDataVersion + ") is incorrect! Found V4V3Diff blob "
                    + "but size is " + wDiffSize + ", expected " 
                    + sizeV4V3DiffAuthData + "."
                    );
            }

            fltConsoleTrustRating = reader.ReadSingle();
            flowToken = new Floken(reader);

            if (dwUserPrivileges == null)
            {
                dwUserPrivileges = new uint[XOn.XONLINE_MAX_LOGON_USERS,XOn.XONLINE_NUM_PRIVILEGE_DWORDS];
            }

            // Read in per-user privileges
            int i, j;
            for ( i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                for ( j = XOn.XONLINE_NUM_COMMON_PRIVILEGES_DWORDS;
                      j < XOn.XONLINE_NUM_PRIVILEGE_DWORDS;
                      j++ )
                {
                    dwUserPrivileges[i,j] = reader.ReadUInt32();
                }

                // Was there a user present in this slot?
                if (xUsers[i].qwUserID == 0)
                {
                    continue;
                }

                // Since there is a user at this slot, copy in the base services and
                // machine privileges for this user.
                for ( j = 0;
                      j < XOn.XONLINE_NUM_COMMON_PRIVILEGES_DWORDS;
                      j++ )
                {
                    dwUserPrivileges[i,j] = dwPrivileges[j];
                }
            }

            // This is actually a V4 Authdata, not a V3, so promote it.
            wAuthDataVersion = XONLINE_XENON2_AUTHDATA_VERSION;
            wAuthDataSize = sizeXenon2AuthData;
        }

        private void WriteXenonSgInfo(BinaryWriter w)
        {
            long startPosition = w.BaseStream.Position;

            int i;

            w.Write(XONLINE_XENON_AUTHDATA_VERSION);
            w.Write( (ushort) sizeXenonAuthData);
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
            Debug.Assert( dwPrivileges.Length == XOn.XONLINE_NUM_PRIVILEGE_DWORDS );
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

            for (i=0; i < XOn.XONLINE_MAX_DWORD_SERVICEIDS; i++)
            {
                w.Write(dwServiceIds[i]);
            }

            for (i=0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++)
            {
                w.Write(dwAltTitleID[i]);
            }

            w.Write(key);
            long endPosition = w.BaseStream.Position;

            Debug.Assert( sizeXenonAuthData == (endPosition - startPosition) );
        }

        private void WriteXenonV2SgInfo(BinaryWriter w)
        {
            long startPosition = w.BaseStream.Position;

            int i,j;

            w.Write(XONLINE_XENON2_AUTHDATA_VERSION);
            w.Write( (ushort) sizeXenon2AuthData);

            w.Write(wMajorVersion);
            w.Write(wMinorVersion);
            w.Write(wBuildNumber);
            w.Write(wQFENumber);
            w.Write(dwAuthDataFlags);
            w.Write(qwXboxID);
            w.Write(fltConsoleTrustRating);
            w.Write(dwTitleID);
            w.Write(dwTitleVersion);
            w.Write(dwTitleRegion);
            w.Write(dwConsoleRegion);
            w.Write(dwMediaID);
            w.Write(wLanguageID);

            w.Write(wNumDwordServices);
            for (i=0; i < XOn.XONLINE_MAX_DWORD_SERVICEIDS; i++)
            {
                w.Write(dwServiceIds[i]);
            }

            for (i=0; i < xUsers.Length; i++)
            {
                w.Write(xUsers[i].qwUserID);
                w.Write(xUsers[i].dwUserFlags);
            }

            for (i=0; i < xUsers.Length; i++)
            {
                w.Write(xUsers[i].userTrust);
            }

            for (i=0; i < XOn.XONLINE_NUM_BASE_SERVICES_DWORDS; i++)
            {
                w.Write(dwPrivileges[i]);
            }
            w.Write(dwPrivileges[XOn.XONLINE_NUM_BASE_SERVICES_DWORDS]);

            for (i=0; i < xUsers.Length; i++)
            {
                for (j = XOn.XONLINE_NUM_COMMON_PRIVILEGES_DWORDS;
                     j < XOn.XONLINE_NUM_PRIVILEGE_DWORDS;
                     j++)
                {
                    w.Write( dwUserPrivileges[i,j] );
                }
            }

            for (i=0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++)
            {
                w.Write(dwAltTitleID[i]);
            }

            flowToken.Write(w);

            w.Write( new byte[sizeXenon2AuthDataReserved] );
            w.Write(key);

            Debug.Assert( sizeXenon2AuthData == (w.BaseStream.Position - startPosition) );
        }

        private void WriteAuthDataV4V3Diff(BinaryWriter w)
        {
            // What's new?
            //   console trust rating (4 bytes)
            //   flow token (8 bytes)
            //   per-user privileges (12 DWORDS, 48 bytes)

            long startPosition = w.BaseStream.Position;
            int i,j;

            w.Write((ushort)XONLINE_V4V3DIFF_AUTHDATA_VERSION);
            w.Write((ushort)sizeV4V3DiffAuthData);
            w.Write(fltConsoleTrustRating);
            flowToken.Write(w);

            // 96 bits, or 3 DWORDS, per user
            for (i=0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
            {
                for (j = XOn.XONLINE_NUM_COMMON_PRIVILEGES_DWORDS;
                     j < XOn.XONLINE_NUM_PRIVILEGE_DWORDS;
                     j++)
                {
                    w.Write( dwUserPrivileges[i,j] );
                }
            }

            Debug.Assert( sizeV4V3DiffAuthData == (w.BaseStream.Position - startPosition) );
        }

        // }}}
#endregion

        private byte[] BuildRequest(IPAddress ip, ushort port)
        {
            byte[] addr = ip.GetAddressBytes();
            uint ipaZ   = ((uint)addr[0]) + ((uint)addr[1] << 8) + ((uint)addr[2] << 16) + ((uint)addr[3] << 24);
            thisRequestNumber = Interlocked.Increment(ref staticRequestNumber);

            if (_useOldProtocol)
            {
                MemoryStream ms = new MemoryStream();
                BinaryWriter wr = new BinaryWriter(ms);
                sgMessageHeader header;
                sgMessageSpiRequest req;
                byte[] reqSize;

                // build the data into structs for clean maintenance
                header._wType = SGMSG_TYPE_SPIDATA_REQ;
                header._cbEnt = sizeMessageHeader + sizeMessageSpiRequest;
                req._dwReqNum = (uint)thisRequestNumber;
                req._ipaZ     = ipaZ;
                req._ipportZ  = port;

                // now stream the structs out into a byte array.
                wr.Write(header._wType);
                wr.Write(header._cbEnt);
                wr.Write(req._dwReqNum);
                wr.Write(req._ipaZ);
                wr.Write(req._ipportZ);
                reqSize = ms.ToArray();
                Debug.Assert (reqSize.Length == header._cbEnt);

                return reqSize;

            }
            else
            {
#if USEPROTOCOL
                // Not available at the moment due to XLUSE and configsn build issues. But 
                // this is the better way to do this.
                CSgMsgSpiReq2 req = new CSgMsgSpiReq2();
                req._dwReqNum = (uint)thisRequestNumber;
                req._ipaZ = ipaZ;
                req._ipportZ = port;
                req._wAuthDataVersion = XONLINE_XENON2_AUTHDATA_VERSION;
                byte[] reqBytes = req.ToArray();

                Debug.Assert(reqBytes.Length == req.header._cbEnt);
                return reqBytes;
#else
                MemoryStream ms = new MemoryStream(sizeMessageHeader + sizeMessageSpiRequest);
                BinaryWriter wr = new BinaryWriter(ms);
                ushort cbEnt = sizeMessageHeader + sizeMessageSpiRequest2;
                wr.Write((ushort)SGMSG_TYPE_SPIDATA_REQ2);
                wr.Write((ushort)cbEnt);
                wr.Write((uint)thisRequestNumber);
                wr.Write((uint)ipaZ);
                wr.Write((ushort)port);
                wr.Write((ushort)XONLINE_XENON2_AUTHDATA_VERSION);  // this is the version we want, but we'll accept older

                byte[] reqBytes = ms.ToArray();
                Debug.Assert(reqBytes.Length == cbEnt);
                return reqBytes;
#endif
            }
        }

        bool VerifyResponse(BinaryReader br, bool verifyRequestNum)
        {
            sgMessageHeader header;
            sgMessageSpiResponse reply;

            header._wType = br.ReadUInt16();
            if (header._wType != SGMSG_TYPE_SPIDATA_REP)
            {
                throw new ExceptionWithEventId (XEvent.Id.AUTHDATA_BAD_SG_AUTHDATA_1, "SGInfo: Unhandleable response type 0x" + header._wType.ToString("x"));
            }

            header._cbEnt = br.ReadUInt16();
            if (header._cbEnt != (sizeMessageHeader + sizeMessageSpiResponse))
            {
                throw new ExceptionWithEventId (XEvent.Id.AUTHDATA_BAD_SG_AUTHDATA_2, "SGInfo: Unexpected SG reply size (" + header._cbEnt + ")."
                    + " Expected size is " + (sizeMessageHeader + sizeMessageSpiResponse));
            }

            reply._dwReqNum = br.ReadUInt32();
            reply._ipaZ = br.ReadUInt32();
            reply._ipportZ = br.ReadUInt16();
            reply._fNotFound = br.ReadByte();

            // make sure reqnum is the same as the request we sent.
            if (verifyRequestNum && reply._dwReqNum != (uint)thisRequestNumber)
            {
                return false;
            }

            if (reply._fNotFound != 0)
            {
                IPAddress ipZ = new IPAddress (reply._ipaZ);
                throw new ExceptionWithEventId (XEvent.Id.AUTHDATA_BAD_SG_AUTHDATA_3, "SGInfo: SG replies saying auth data NOT FOUND for " +
                    ipZ.ToString() + ":" + reply._ipportZ + " (DMZ)");
            }

            // next reade the header on the auth data itself (as distinct from the
            // header on the SG reply, which is read above).
            header._wType = br.ReadUInt16();
            if (header._wType != SGMSG_TYPE_SPIDATA)
            {
                throw new ExceptionWithEventId (XEvent.Id.AUTHDATA_BAD_SG_AUTHDATA_4, "SGInfo: Unexpected auth payload type 0x" + header._wType.ToString("x")
                    + "... Expected type SGMSG_TYPE_SPIDATA" );
            }

            header._cbEnt = br.ReadUInt16();
            if ( header._cbEnt != sizeSpiData )
            {
                throw new ExceptionWithEventId (XEvent.Id.AUTHDATA_BAD_SG_AUTHDATA_5, "SGInfo: Unexpected SG auth data size (" + header._cbEnt + ")."
                    + " Expected size is " + sizeSpiData);
            }

            // if we made it this far, we should be ready to roll.
            return true;
        }


        public override string ToString()
        {
            try
            {
                int i;
                int count;
                StringBuilder bldr = new StringBuilder();

                if (wAuthDataVersion != XONLINE_XENON2_AUTHDATA_VERSION)
                {
                    // Only log version if not the latest
                    bldr.AppendFormat("Version: {0}\r\n", wAuthDataVersion);
                }

                // The SGIPPORT header, basically
                bldr.AppendFormat("Source: {0}:{1} ({2})\r\n",
                                  _srcIP, (ushort)IPAddress.NetworkToHostOrder((short)_srcPort),
                                  _sgInfoSource);

                // From inside the SGInfo data, presumably the Internet IP of the client.
                // Little fuzzier for HTTPAuthData.
                bldr.AppendFormat("ExternalIP: {0}:{1}\r\n",
                                  ClientIP, (ushort)IPAddress.NetworkToHostOrder((short)ClientPort));

                bldr.AppendFormat("Nonce: {0:X16}\r\n", _liNonce);
                bldr.AppendFormat("KeyExFlags: 0x{0:X}\r\n", _wFlagsKeyEx);
                bldr.Append("TitleId: 0x");
                bldr.Append(TitleId.ToString("X"));
                bldr.Append("\r\nTitleVer: 0x");
                bldr.Append(dwTitleVersion.ToString("X"));
                bldr.Append("\r\nTitleRgn: 0x");
                bldr.Append(dwTitleRegion.ToString("X"));
                bldr.Append("\r\nConsoleRgn: 0x");
                bldr.Append(dwConsoleRegion.ToString("X"));
                bldr.Append("\r\nMediaID: 0x");
                bldr.Append(dwMediaID.ToString("X"));
                bldr.Append("\r\nLanguageID: ");
                bldr.Append(wLanguageID);
                bldr.Append("\r\nAuthDataFlags: 0x");
                bldr.Append(dwAuthDataFlags.ToString("X"));

                bldr.AppendFormat("\r\nXboxLibVer: {0}.{1}.{2}.{3}", wMajorVersion, wMinorVersion, wBuildNumber, wQFENumber);
                bldr.AppendFormat("\r\nMachineId: 0x{0:X16}", MachineId);
                bldr.AppendFormat("\r\nPlatform: {0}", GetPlatformType());

                count = 0;
                for (i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++)
                {
                    if (xUsers != null && xUsers[i].qwUserID != 0)
                    {
                        bldr.Append("\r\nU" + i.ToString() + ": 0x" + xUsers[i].qwUserID.ToString("X") + " (" + xUsers[i].dwUserFlags.ToString("X") + "," + xUsers[i].userTrust.ToString() + ")");
                        ++count;
                    }

                }
                if (count == 0)
                {
                    bldr.Append("\r\nno users present.");
                }

                count = 0;
                bldr.Append("\r\nServices: ");
                for (i = 0; i < XOn.XONLINE_MAX_PRIVILEGE_ID / 2; i++)
                {
                    if ( dwPrivileges != null && IsServicePresent(i) )
                    {
                        if (++count > 1)
                            bldr.Append(",");
                        bldr.Append(i.ToString());
                    }
                }
                for (i = 0; i < XOn.XONLINE_MAX_DWORD_SERVICEIDS; i++)
                {
                    if (dwServiceIds != null && dwServiceIds[i] != 0)
                    {
                        if (++count > 1)
                            bldr.Append(",");
                        bldr.Append("0x" + dwServiceIds[i].ToString("X"));
                    }
                }
                if (count == 0)
                {
                    bldr.Append("no services present (WARNING: TEST ONLY!)");
                }

                count = 0;
                bldr.Append("\r\nPrivileges: ");
                for (i = XOn.XONLINE_MAX_PRIVILEGE_ID / 2; i < XOn.XONLINE_MAX_PRIVILEGE_ID; i++)
                {
                    if ( IsPrivilegePresent(i) )
                    {
                        if (++count > 1)
                            bldr.Append(",");
                        bldr.Append(i.ToString());
                    }
                }

                count = 0;
                for (i = 0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++)
                {
                    if (dwAltTitleID != null && dwAltTitleID[i] != 0)
                    {
                        bldr.Append("\r\nAltTitleID" + i.ToString() + ": 0x" + dwAltTitleID[i].ToString("X"));
                        ++count;
                    }
                }
                if (count == 0)
                {
                    bldr.Append("\r\nno AltTitleID present");
                }

                return bldr.ToString();
            }
            catch(Exception e)
            {
                return "Error building SGInfo.ToString(): " + e.ToString();
            }
        }


        public string ToXomLogString()
        {
            try
            {
                StringBuilder bldr = new StringBuilder();

                bldr.Append(TitleId.ToString("X8")+"|");
                bldr.Append(dwTitleVersion.ToString("X8")+"|");
                bldr.Append(dwTitleRegion.ToString("X8")+"|");
                bldr.Append(ClientIP.ToString() + "|");
                bldr.Append(MachineId.ToString("X16")+"|");

                for (int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++)
                {
                    if (xUsers != null && xUsers[i].qwUserID != 0)
                    {
                        bldr.Append(xUsers[i].qwUserID.ToString("X16") + "|" );
                    }
                    else
                    {
                        bldr.Append("0|");
                    }

                }

                return bldr.ToString();
            }
            catch(Exception e)
            {
                return "Error building SGInfo.ToXomLogString(): " + e.ToString();
            }
        }


        // public accessors and helper methods
        public ushort AuthDataVersion { get { return wAuthDataVersion; } }
        public ushort AuthDataSize { get { return wAuthDataSize; } }

        public ushort MajorVersion { get { return wMajorVersion; } }
        public ushort MinorVersion { get { return wMinorVersion; } }
        public ushort BuildNumber { get { return wBuildNumber; } }
        public ushort QFENumber { get { return wQFENumber; } }

        public uint ClientVersion
        {
            get {
                return (uint) ((MajorVersion &    0xF) << 28) |
                       (uint) ((MinorVersion &    0xF) << 24) |
                       (uint) ((BuildNumber  & 0xFFFF) <<  8) |
                       (uint)  (QFENumber    &   0xFF);
            }
        }

        public uint AltTitleId1 { get { return dwAltTitleID[ 0 ]; } }
        public uint AltTitleId2 { get { return dwAltTitleID[ 1 ]; } }
        public uint AltTitleId3 { get { return dwAltTitleID[ 2 ]; } }
        public uint AltTitleId4 { get { return dwAltTitleID[ 3 ]; } }
        public uint TitleRegion { get { return dwTitleRegion; } }
        public ushort ClientPort { get { return _ipportI; } }

        public uint TitleId
        {
            get { return dwTitleID; }
        }

        public uint TitleVersion
        {
            get { return dwTitleVersion; }
        }

        public uint ConsoleRegion
        {
            get { return dwConsoleRegion; }
        }

        public uint MediaID
        {
            get { return dwMediaID; }
        }

        public ushort LanguageID
        {
            get { return wLanguageID; }
        }

        public uint AuthDataFlags
        {
            get { return dwAuthDataFlags; }
        }

        public ulong MachineId
        {
            get { return qwXboxID; }
        }

        public IPAddress ClientIP
        {
            get { return new IPAddress(_ipaI); }
        }

        public ulong TimeSessionStarted
        {
            get { return _liTimeInit; }
        }

        public XUIDAndTrust[] LogonUsers
        {
            get { return xUsers; }
        }

        public ulong PrimaryUserXuid
        {
            get 
            {
                // Return first signed-in users. This is consistent with how we've been 
                // doing this for the BI team, but is still somewhat arbitrary.
                int userIndex = PrimaryUserIndex;
                if (userIndex >= 0)
                {
                    return xUsers[userIndex].qwUserID;
                }
                return 0;
            }
        }

        public int PrimaryUserIndex
        {
            get 
            {
                // Return first signed-in users. This is consistent with how we've been 
                // doing this for the BI team, but is still somewhat arbitrary.
                for (int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++)
                {
                    if (xUsers[i].qwUserID != 0 && !xUsers[i].IsGuest())
                    {
                        return i;
                    }
                }
                return -1;
            }
        }

        public ulong Nonce
        {
            get { return _liNonce; }
        }

        public Floken FlowToken
        {
            get { return flowToken; }
        }

        public float ConsoleTrustRating
        {
            get { return fltConsoleTrustRating; } 
        }

        public byte[] SGAddr 
        {
            get
            {
                byte[] copy = null;
                if (_sgaddr != null)
                {
                    copy = new byte[_sgaddr.Length];
                    for (int i = 0; i < _sgaddr.Length; ++i)
                    {
                        copy[i] = _sgaddr[i];
                    }
                }
                
                return copy;
            }
        }

        public bool IsUserPresent(ulong xuid)
        {
            int i;

            if (xuid != 0)
            {
                for(i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
                {
                    if(xUsers[i].qwUserID == xuid && !xUsers[i].IsGuest())
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool CanUserPurchase(ulong xuid)
        {
            int i;

            if (xuid != 0)
            {
                for(i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
                {
                    if(xUsers[i].qwUserID == xuid)
                    {
                        if(xUsers[i].CanPurchase())
                        {
                            return true;
                        }
                    }
                }
            }

            // user not found, or can't purchase
            return false;
        }

        public byte GetUserCountry(ulong xuid)
        {
            int i;

            if (xuid != 0)
            {
                for(i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
                {
                    if(xUsers[i].qwUserID == xuid && !xUsers[i].IsGuest())
                    {
                        return (xUsers[i].UserCountry());
                    }
                }
            }

            // user not found
            return 0;
        }

        public byte GetUserLanguage(ulong userId)
        {
            int i;

            if (userId != 0)
            {
                for(i=0; i < XOn.XONLINE_MAX_LOGON_USERS; i++)
                {
                    if(xUsers[i].qwUserID == userId && !xUsers[i].IsGuest())
                    {
                        return xUsers[i].UserLanguage();
                    }
                }
            }

            // user not found
            return 0;
        }

        public byte GetUserTier(ulong xuid)
        {
            int i;

            if (xuid != 0)
            {
                for(i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
                {
                    if(xUsers[i].qwUserID == xuid && !xUsers[i].IsGuest())
                    {
                        return (xUsers[i].UserTier());
                    }
                }
            }

            // user not found
            return 0;
        }

        public float GetUserTrust(ulong xuid)
        {
            int i;

            if (xuid != 0)
            {
                for(i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++ )
                {
                    if(xUsers[i].qwUserID == xuid && !xUsers[i].IsGuest())
                    {
                        return (xUsers[i].userTrust);
                    }
                }
            }

            // user not found
            return Single.NaN;
        }

        public bool IsServicePresent(XOService serviceId)
        {
            return IsServicePresent((int) serviceId);
        }

        public bool IsServicePresent(int serviceId)
        {
            // base services are represented using the privilege bits
            // dword services are stored in a separate four element array
            if ( serviceId < XOn.XONLINE_MAX_PRIVILEGE_ID )
            {
                // We explicitly don't allow the caller to determine if
                // anything other than a service is present
                if (serviceId >= XOn.MPRIVILEGE_MIN)
                {
                    return false;
                }

                // find the DWORD containing this bit
                int dwordIndex = serviceId / 32;

                // find the bit offset within the DWORD
                int bitIndex = serviceId - dwordIndex*32;

                // create the mask
                uint mask = ((uint)1) << bitIndex;

                if ( (dwPrivileges[dwordIndex] & mask) == mask )
                {
                    return true;
                }
            }
            else
            {
                for (int i=0; i < dwServiceIds.Length; i++)
                {
                    if ( dwServiceIds[i] == (uint)serviceId )
                    {
                        return true;
                    }
                }
            }

            // service not found
            return false;
        }

        public bool IsPrivilegePresent(int privilegeId)
        {
            // Explicitly don't allow the calller to check for anything
            // other than privileges
            if (privilegeId < XOn.MPRIVILEGE_MIN || 
                privilegeId >= XOn.XONLINE_MAX_PRIVILEGE_ID)
            {
                return false;
            }

            // find the DWORD containing this bit
            int dwordIndex = privilegeId / 32;

            // find the bit offset within the DWORD
            int bitIndex = privilegeId - dwordIndex*32;

            // create the mask
            uint mask = ((uint)1) << bitIndex;

            return ((dwPrivileges[dwordIndex] & mask) == mask);
        }

        public bool IsPrivilegePresent(ulong xuid, int privilegeId)
        {
            // Explicitly don't allow the calller to check for anything
            // other than privileges
            if (privilegeId < XOn.MPRIVILEGE_MIN || 
                privilegeId >= XOn.XONLINE_MAX_PRIVILEGE_ID ||
                xuid == 0)
            {
                return false;
            }

            // find the DWORD containing this bit
            int dwordIndex = privilegeId / 32;

            // find the bit offset within the DWORD
            int bitIndex = privilegeId - dwordIndex*32;

            // create the mask
            uint mask = ((uint)1) << bitIndex;

            int i;

            for (i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++)
            {
                if (xUsers[i].qwUserID == xuid && !xUsers[i].IsGuest())
                {
                    return ((dwUserPrivileges[i,dwordIndex] & mask) == mask);
                }
            }
            return false;
        }

        public byte[] GetMachinePrivileges()
        {
            List<byte> retServices = new List<byte>(64);
            for (int i = XOn.MPRIVILEGE_MIN; i < XOn.MPRIVILEGE_MAX; i++)
            {
                if (dwPrivileges != null && IsPrivilegePresent(i))
                {
                    retServices.Add((byte)i);
                }
            }
            return retServices.ToArray();
        }

        public byte[] GetUserPrivileges(ulong xuid)
        {
            List<byte> retPrivs = new List<byte>(64);
            for (int i = 0; i < XOn.XONLINE_MAX_LOGON_USERS; i++)
            {
                if (xUsers[i].qwUserID == xuid && !xUsers[i].IsGuest())
                {
                    for (int privilegeId = XOn.MPRIVILEGE_MAX; privilegeId < XOn.XONLINE_MAX_PRIVILEGE_ID; privilegeId++)
                    {
                        // find the DWORD containing this bit
                        int dwordIndex = privilegeId / 32;

                        // find the bit offset within the DWORD
                        int bitIndex = privilegeId - dwordIndex * 32;

                        // create the mask
                        uint mask = ((uint)1) << bitIndex;

                        bool hasPrivilege = ((dwUserPrivileges[i, dwordIndex] & mask) == mask);
                        if (hasPrivilege)
                        {
                            retPrivs.Add((byte)privilegeId);
                        }
                    }
                }
            }
            return retPrivs.ToArray();
        }

        public uint[] GetServices()
        {
            List<uint> retServices = new List<uint>(64);
            int i;
            for (i = 0; i < XOn.MPRIVILEGE_MIN; i++)
            {
                if (dwPrivileges != null && IsServicePresent(i))
                {
                    retServices.Add((uint)i);
                }
            }
            for (i = 0; i < XOn.XONLINE_MAX_DWORD_SERVICEIDS; i++)
            {
                if (dwServiceIds != null && dwServiceIds[i] != 0)
                {
                    retServices.Add(dwServiceIds[i]);
                }
            }
            return retServices.ToArray();
        }

        // PlatformType
        // Returns the client's platform type. Returns one of the XOn.XPLT_* constants.
        public byte GetPlatformType()
        {
            return GetPlatformType(HttpContextAdapter.Current);
        }

        public byte GetPlatformType(HttpContextAdapter ctx)
        {
            // Find out what sort of machine the client is. Each platform type has
            // its own range of ids so that's easy to figure out. The only trick is
            // that an Xbox 360 running in backcompat mode should be treated as an
            // Xbox 1.

            if(IsSgInfoSourceInternal)
            {
                string h = null;
                try
                {
                    if (ctx != null)
                    {
                        h = ctx.Request.Headers[XHttpHdr.XPLT];
                    }
                } catch (Exception) {}

                if (h == null)
                {
                    // generic bucket
                    return XOn.XPLT_INTERNAL;
                }
                // Expected to be: XPLT_INTERNAL_*
                byte plat = byte.Parse(h);
                return plat;
            }
            else if((this.AuthDataFlags & XONLINE_AUTHDATA_FLAGS_ISXENONBACKCOMPAT) != 0)
            {
                return XOn.XPLT_XBOX1;
            }
            else
            {
                try
                {
                    return XOn.XboxId.GetPlatformType(this.MachineId);
                }
                catch (Exception e)
                {
                    throw new Exception(
                        string.Format("Invalid platform type. Machine-id=0x{0}, Flags=0x{1}",
                                  this.MachineId,
                                  this.AuthDataFlags), e);
                }
            }
        }

        // IsXbox360
        // Returns whether the client is Xbox360
        public bool _IsXbox360()
        {
            return GetPlatformType() == XOn.XPLT_XBOX360;
        }

        // IsXbox
        // Returns whether the client is an original Xbox
        public bool _IsXbox()
        {
            return GetPlatformType() == XOn.XPLT_XBOX1;
        }

        // IsPc
        // Returns whether the client is a PC (Panorama)
        public bool _IsPc()
        {
            return GetPlatformType() == XOn.XPLT_PC;
        }

        public static void VerifyPlatformType(params byte[] xplts)
        {
            if (AuthToggle.Off)
                return;

            SGInfo sg = SGInfo.Current;

            byte xpltFromSg = sg.GetPlatformType();
            if (!Array.Exists(xplts, delegate(byte b) { return b == xpltFromSg; }))
            {
                throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_VERIFICATION_ERROR_10,
                    String.Format(
                    EnumerableFormatter.Instance,
                    "SGInfo.Verify: None of the platform types in {0:ef} can be verified (SG says {1}).",
                    xplts, xpltFromSg));
            }
        }

        // IsInternal
        // Returns whether the client is internal (cross-service communication, webcache,
        // etc.)
        public bool _IsInternal()
        {
            byte plat = GetPlatformType();
            return
                plat == XOn.XPLT_INTERNAL ||
                plat == XOn.XPLT_INTERNAL_XBOXCOM ||
                plat == XOn.XPLT_INTERNAL_ZUNE ||
                plat == XOn.XPLT_INTERNAL_XNA ||
                plat == XOn.XPLT_INTERNAL_WGX ||
                plat == XOn.XPLT_INTERNAL_LIVEN;
        }

        // IsFromLiveCache
        // Returns whether the is being made through LiveCache.
        public bool _IsFromLiveCache()
        {
            byte plat = GetPlatformType();
            return
                plat == XOn.XPLT_INTERNAL_XBOXCOM ||
                plat == XOn.XPLT_INTERNAL_ZUNE ||
                plat == XOn.XPLT_INTERNAL_XNA ||
                plat == XOn.XPLT_INTERNAL_WGX ||
                plat == XOn.XPLT_INTERNAL_LIVEN;
        }

        // IsLimited
        // Returns whether the client is marked with the Limited Machine flag
        public bool _IsLimited()
        {
            return ((this.AuthDataFlags & XONLINE_AUTHDATA_FLAGS_ISLIMITEDMACHINE) != 0);
        }

        // IsBeta
        // Returns whether the client has the beta bit set
        public bool _IsBeta()
        {
            return ((this.dwAuthDataFlags & XONLINE_AUTHDATA_FLAGS_ISBETAMACHINE) != 0);
        }

        public byte[] SignWithKey( byte[] data, int offset, int count )
        {
            HMACSHA1 shaM = new HMACSHA1(key);

            shaM.ComputeHash(data, offset, count);

            return shaM.Hash;
        }

        //
        // Set of public functions to perform verification on users, machines, and titles.
        //  All of these functions will throw exceptions if data doesn't match.
        //

        public static void VerifyMachineId(ulong machineId)
        {
            if (AuthToggle.Off)
                return;

            SGInfo sg = SGInfo.Current;

            if( sg.MachineId != machineId )
            {
                throw new ExceptionWithEventId( XEvent.Id.AUTHDATA_VERIFICATION_ERROR_3, "SGInfo.Verify: Machine " + machineId.ToString("X") + " cannot be verified "
                    + "(SG says " + sg.MachineId.ToString("X") + ")");
            }
        }

        public void VerifyMachineId2(ulong machineId)
        {
            if (AuthToggle.Off)
                return;

            if( this.MachineId != machineId )
            {
                throw new ExceptionWithEventId( XEvent.Id.COMMON_HACK_61, "SGInfo.Verify: Machine " + machineId.ToString("X") + " cannot be verified "
                    + "(SG says " + this.MachineId.ToString("X") + ")");
            }
        }

        public static void VerifyServiceId(XOService serviceId)
        {
            if (AuthToggle.Off)
                return;

            SGInfo sg = SGInfo.Current;

            if( !sg.IsServicePresent(serviceId) )
            {
                throw new ExceptionWithEventId( XEvent.Id.AUTHDATA_VERIFICATION_ERROR_4, "SGInfo.Verify: Machine " + sg.MachineId.ToString("X") +
                    " is not supposed to have access to this service ("+ (int)serviceId + ")");
            }
        }

        public static void VerifyTitleId(uint titleId)
        {
            if (AuthToggle.Off)
                return;

            SGInfo sg = SGInfo.Current;

            if( titleId != sg.TitleId )
            {
                throw new ExceptionWithEventId( XEvent.Id.AUTHDATA_VERIFICATION_ERROR_5, "SGInfo.Verify: Title ID *" + titleId.ToString("X") + "* (SG says " + sg.TitleId.ToString("X")
                    + ") cannot be verified [" + "machine " + sg.MachineId.ToString("X") + "]");
            }
        }

        public void VerifyTitleId2(uint titleId)
        {
            if (AuthToggle.Off)
                return;

            if( titleId != this.TitleId )
            {
                throw new ExceptionWithEventId( XEvent.Id.COMMON_HACK_64, "SGInfo.Verify: Title ID *" + titleId.ToString("X") + "* (SG says " + this.TitleId.ToString("X")
                    + ") cannot be verified [" + "machine " + this.MachineId.ToString("X") + "]");
            }
        }

        // Returns true if the title id in the authdata is the title id of either
        // xbox dashboard, xenon dashboard or xbox.com
        public static bool IsDashboardTitleId()
        {
            if(AuthToggle.Off)
                return true;

            SGInfo sg = SGInfo.Current;

            if(sg.TitleId == XOn.DASH_TITLE_ID)
            {
                if((sg.dwAuthDataFlags & XONLINE_AUTHDATA_FLAGS_ISXENON_MASK) != 0)
                {
                    throw new ExceptionWithEventId(XEvent.Id.COMMON_HACK_65, string.Format(
                        "Detected xbox dashboard title id running on a xenon console. "+
                        "MachineId: 0x{0} Client-Ip: {1}",
                        sg.MachineId.ToString("X"), sg.ClientIP.ToString()));
                }

                return true;
            }
            else if(sg.TitleId == XOn.XENON_DASH_TITLE_ID)
            {
                if((sg.dwAuthDataFlags & XONLINE_AUTHDATA_FLAGS_ISXENON_MASK) == 0)
                {
                    throw new ExceptionWithEventId(XEvent.Id.COMMON_HACK_66, string.Format(
                        "Detected xenon dashboard title id running on a xbox console. "+
                        "MachineId: 0x{0} Client-Ip: {1}",
                        sg.MachineId.ToString("X"), sg.ClientIP.ToString()));
                }

                return true;
            }
            else if(sg.TitleId == XOn.XENON_LIVE_SIGNUP_TITLE_ID)
            {
                if((sg.dwAuthDataFlags & XONLINE_AUTHDATA_FLAGS_ISXENON_MASK) == 0)
                {
                    throw new ExceptionWithEventId(XEvent.Id.COMMON_HACK_67, string.Format(
                        "Detected Xenon Live Signup title id running on an Xbox console. "+
                        "MachineId: 0x{0} Client-Ip: {1}",
                        sg.MachineId.ToString("X"), sg.ClientIP.ToString()));
                }

                return true;
            }
            else if(sg.TitleId == XOn.WEB_TITLE_ID)
            {
                return true;
            }

            return false;
        }

        // Returns true if the title id in the authdata is the title id of xbox.com or zune.net
        public static bool IsWebTitleId()
        {
            if(AuthToggle.Off)
                return true;

            return (SGInfo.Current.TitleId == XOn.WEB_TITLE_ID || SGInfo.Current.TitleId == XOn.ZUNE_TITLE_ID);
        }

        // IsXbox360
        // Returns whether the client is Xbox360
        public static bool IsXbox360()
        {
            return SGInfo.Current._IsXbox360();
        }

        // IsXbox
        // Returns whether the client is an original Xbox
        public static bool IsXbox()
        {
            return SGInfo.Current._IsXbox();
        }

        // IsPc
        // Returns whether the client is a PC (Panorama)
        public static bool IsPc()
        {
            return SGInfo.Current._IsPc();
        }

        // IsInternal
        // Returns whether the client is internal (cross-service communication, webcache,
        // etc.)
        public static bool IsInternal()
        {
            return SGInfo.Current._IsInternal();
        }

        // IsFromLiveCache
        // Returns whether the call is being made through LiveCache.
        public static bool IsFromLiveCache()
        {
            return SGInfo.Current._IsFromLiveCache();
        }

        // IsLimited
        // Returns whether the client is marked with the Limited Machine flag
        public static bool IsLimited()
        {
            return SGInfo.Current._IsLimited();
        }

        // IsBeta
        // Returns whether the client is marked with the Beta Machine flag
        public static bool IsBeta()
        {
            return SGInfo.Current._IsBeta();
        }

        // IsActiveAuth
        // Returns whether this client came from the ActiveAuth module / gateway. If so,
        // SGInfo really doesn't apply, and you should be using AAInfo instead.
        public static bool IsActiveAuth()
        {
            // 1. Check context (from aamodule on local machine).
            // 2. Check headers (from authsg remotely).
            return AAInfo.IsActiveAuthAvailable;
        }

        // PlatformType
        // Returns the client's platform type. Returns one of the XOn.XPLT_* constants.
        public static byte GetPlatform()
        {
            return SGInfo.Current.GetPlatformType();
        }

        // VerifyDashboardTitleId
        // This method started out just checking the title-id but at some point it
        // started doing way more stuff. Its core goal remains, which is to restrict
        // access to account management / PII / billing APIs.
        public static void VerifyDashboardTitleId()
        {
            if(IsXbox() && IsDashboardTitleId())
            {
                // Original Xbox can only access using dashboard title id
                return;
            }

            if(IsXbox360() || IsInternal())
            {
                // Xbox 360 and internal calls have access using whatever title-id.
                // Original comment for historical purposes:
                // Xenon calls lots of account/marketplace SPIs from the HUD which uses
                // the "identity" of whatever title id it's running under. And this check
                // is breaking a bunch of scenarios. We could just remove the check from
                // all of those SPIs except that some of them are also called by Xbox and
                // we've got more confidence on xenon's security than we have on xbox's.
                // Not that this check is going to prevent much, it was more a kind of
                // assert for us anyways.
                return;
            }

            if(IsPc() && Config.GetBoolSetting(Setting.global_enableTestApis))
            {
                // PCs have access only if test APIs are enabled globally
                return;
            }

            // Access is denied to any other configuration

            throw new ExceptionWithEventId(XEvent.Id.COMMON_HACK_68, string.Format(
                    "SGInfo.VerifyDashboardTitleId: Access denied to title-id (0x{0}) / "+
                    "platform ({1}) configuration.",
                    SGInfo.Current.TitleId.ToString("X8"), SGInfo.GetPlatform().ToString()));
        }

        // Verifies if the title id in the authdata is the title id of xbox.com
        // Throws an exception if not
        public static void VerifyWebTitleId()
        {
            if(!IsWebTitleId())
            {
                throw new ExceptionWithEventId(XEvent.Id.COMMON_HACK_69, string.Format(
                    "SGInfo.VerifyDashboardTitleId: xbox.com title Id expected. Instead we got: 0x{0}",
                    SGInfo.Current.TitleId.ToString("X8")));
            }
        }

        public static void VerifyFamilyTitleId(uint titleId)
        {
            if (AuthToggle.Off)
                return;

            SGInfo sg = SGInfo.Current;

            if((titleId & XOn.TITLE_FAMILY_MASK) != (sg.TitleId & XOn.TITLE_FAMILY_MASK))
            {
                throw new ExceptionWithEventId( XEvent.Id.COMMON_HACK_70, "SGInfo.Verify: Title ID *" + titleId.ToString("X") + "* (SG says " + sg.TitleId.ToString("X")
                    + ") is not in the same family!");
            }
        }


        public static void VerifyTitleIdOrAlternate(uint titleId)
        {
            if (AuthToggle.Off)
            {
                return;
            }

            SGInfo sg = SGInfo.Current;

            if( titleId == sg.TitleId )
            {
                return;
            }

            for (int i=0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++)
            {
                if (titleId == sg.dwAltTitleID[i])
                {
                    return;
                }
            }

            throw new XRLException(HResult.XONLINE_E_INVALID_TITLE_ID, XEvent.Id.AUTHDATA_VERIFICATION_ERROR_6, "SGInfo.VerifyTitleIdOrAlternate: Title ID *" + titleId.ToString("X") + "* (SG says " + sg.TitleId.ToString("X")
                + "," + sg.dwAltTitleID[0].ToString("X")
                + "," + sg.dwAltTitleID[1].ToString("X")
                + "," + sg.dwAltTitleID[2].ToString("X")
                + "," + sg.dwAltTitleID[3].ToString("X")
                + ") cannot be verified [" + "machine " + sg.MachineId.ToString("X") + "]");
        }

        public void VerifyTitleIdOrAlternate2(uint titleId)
        {
            if (AuthToggle.Off)
            {
                return;
            }

            if( titleId == this.TitleId )
            {
                return;
            }

            for (int i=0; i < XOn.XONLINE_MAX_ALTERNATE_TITLE_ID; i++)
            {
                if (titleId == this.dwAltTitleID[i])
                {
                    return;
                }
            }

            throw new XRLException(HResult.XONLINE_E_INVALID_TITLE_ID, XEvent.Id.COMMON_HACK_72, "SGInfo.VerifyTitleIdOrAlternate: Title ID *" + titleId.ToString("X") + "* (SG says " + this.TitleId.ToString("X")
                + "," + this.dwAltTitleID[0].ToString("X")
                + "," + this.dwAltTitleID[1].ToString("X")
                + "," + this.dwAltTitleID[2].ToString("X")
                + "," + this.dwAltTitleID[3].ToString("X")
                + ") cannot be verified [" + "machine " + this.MachineId.ToString("X") + "]");
        }

        public static void VerifyTitleVersion(uint titleVersion)
        {
            if (AuthToggle.Off)
                return;

            SGInfo sg = SGInfo.Current;

            // only applies to test environments when your sginfo version is 0xFFFFFFFF.
            // This is the special and hopefully temporary hack for the NULL cipher
            // scenarios.
            if (!_verifyTestTitleVersion && sg.TitleVersion == 0xFFFFFFFF)
            {
                return;
            }

            if( titleVersion != sg.TitleVersion )
            {
                throw new ExceptionWithEventId( XEvent.Id.AUTHDATA_VERIFICATION_ERROR_7, "SGInfo.Verify: Title Version *" + titleVersion.ToString("x") + "* (SG says " + sg.TitleVersion.ToString("x")
                    + ") cannot be verified [" + "machine " + sg.MachineId + "]");
            }
        }

        public static void VerifyUserId(ulong xuid)
        {
            if (AuthToggle.Off)
                return;

            SGInfo sg = SGInfo.Current;

            if( !sg.IsUserPresent(xuid) )
            {
                throw new ExceptionWithEventId( XEvent.Id.AUTHDATA_VERIFICATION_ERROR_8, "SGInfo.Verify: *User " + xuid.ToString("X") + "* cannot be verified ["
                    + "machine " + sg.MachineId.ToString("X") + "; title " + sg.TitleId.ToString("X") + "]");
            }
        }

        public static void VerifyUserCountryId(ulong xuid, byte countryId)
        {
            if (AuthToggle.Off)
                return;

            SGInfo sg = SGInfo.Current;

            if ( countryId != sg.GetUserCountry(xuid) )
            {
                throw new ExceptionWithEventId( XEvent.Id.AUTHDATA_VERIFICATION_ERROR_9,
                    "SGInfo.Verify: User country (" + xuid.ToString("x") +
                    ";" + countryId + ") cannot be verified [countryId " +
                    sg.GetUserCountry(xuid) + "]");
            }
        }

        public static void VerifyUserTier(ulong xuid, byte tier)
        {
            if (AuthToggle.Off)
                return;

            SGInfo sg = SGInfo.Current;

            if ( tier != sg.GetUserTier(xuid) )
            {
                throw new ExceptionWithEventId( XEvent.Id.COMMON_HACK_76,
                    "SGInfo.Verify: User tier (" + xuid.ToString("x") +
                    ";" + tier + ") cannot be verified [tier " +
                    sg.GetUserTier(xuid) + "]");
            }
        }


        public static void VerifyPrivilege(params byte[] privileges)
        {
            foreach (byte privilege in privileges)
            {
                if (! HasPrivilege(privilege))
                {
                    SGInfo sg = SGInfo.Current;

                    throw new XRLException(
                        HResult.XONLINE_E_ACCESS_DENIED, XEvent.Id.SGINFO_VERIFY_PRIVILEGE,
                        "SGInfo.Verify: User privilege *" + privilege.ToString() + "* cannot be verified, " +
                        "[ machine " + sg.MachineId.ToString("X") + "]"
                    );
                }
            }
        }

        public static void VerifyPrivilege(ulong xuid, params byte[] privileges)
        {
            foreach (byte privilege in privileges)
            {
                if (! HasPrivilege(xuid, privilege))
                {
                    SGInfo sg = SGInfo.Current;

                    throw new XRLException(
                        HResult.XONLINE_E_ACCESS_DENIED, XEvent.Id.SGINFO_VERIFY_PRIVILEGE,
                        "SGInfo.Verify: User privilege *" + privilege.ToString() + "* cannot be verified, " +
                        "[ user " + xuid.ToString("x") +"] " +
                        "[ machine " + sg.MachineId.ToString("X") + "]"
                    );
                }
            }

        }

        public static bool HasPrivilege(byte priv)
        {
            if (AuthToggle.Off)
                return true;

            SGInfo sg = SGInfo.Current;

            return sg.IsPrivilegePresent((int)priv);
        }

        public static bool HasPrivilege(ulong xuid, byte priv)
        {
            if (AuthToggle.Off)
                return true;

            SGInfo sg = SGInfo.Current;

            return sg.IsPrivilegePresent(xuid, (int)priv);
        }

        // GetUserLocaleList
        // Returns a list of locales for a user sorted by priority. If
        // useUserLanguage==true, the user's live language will be considered
        // and given priority to.
        public static string[] GetUserLocaleList(ulong xuid, bool useUserLanguage)
        {
            string[] list = null;

            try
            {
                if (AuthToggle.Off)
                {
                    return null;
                }

                return SGInfo.Current.GetUserLocaleList2(xuid, useUserLanguage);
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.COMMON_CODE_58, e, "Attempt to build locale threw exception.");
                list = null;
            }

            return list;
        }

        public string[] GetUserLocaleList2(ulong xuid, bool useUserLanguage)
        {
            string[] list = null;

            try
            {
                if (AuthToggle.Off)
                {
                    return null;
                }

                byte    countryId           = xuid != 0 ? this.GetUserCountry(xuid) : (byte)0;
                ushort  userLanguageId      = xuid != 0 ? this.GetUserLanguage(xuid) : (ushort)0;
                ushort  consoleLanguageId   = this.LanguageID;
                string  countryCode         = CountryDictionary.CountryCode(countryId);

                // User language takes precedent over console language
                list = Locale.BuildValidLocaleList(
                    useUserLanguage ? userLanguageId : consoleLanguageId,
                    consoleLanguageId,
                    countryCode);
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.COMMON_CODE_59, e, "Attempt to build locale threw exception.");
                list = null;
            }

            return list;
        }

        // GetPrimaryUserLocale
        // Get a locale string based on the user's country, the console's
        // language and optionally on the user's language (stored on live)
        public string GetPrimaryUserLocale()
        {
            string[] list;

            list = GetUserLocaleList2(PrimaryUserXuid, true);

            if ( (null == list) || (list.Length == 0) )
            {
                return "en-US";  // @@@ Which default?  "en-US" or String.Empty?
            }

            return list[0];
        }


        public static bool IsGuestXuid(ulong xuid)
        {
            return (xuid >= XONLINE_GUEST_XUID_START && xuid <= XONLINE_GUEST_XUID_END);
        }


        public static string ToStr()
        {
            try
            {
                return Current != null ? Current.ToString() : "(sgauth=off)";
            }
            catch(Exception e)
            {
                return "Error from SGInfo.ToString(). Exception:\n"+e.ToString();
            }
        }

        public byte[] ConstructAuthData()
        {
            return ConstructAuthData(wAuthDataVersion);
        }

        protected byte[] ConstructAuthData(ushort authdataVersion)
        {
            MemoryStream m      = new MemoryStream(300);
            BinaryWriter writer = new BinaryWriter(m);

            // Construct either a V3 or V4 authdata response based
            // upon what authdata we were passed
            if (authdataVersion == XONLINE_XENON2_AUTHDATA_VERSION)
            {
                WriteXenonV2SgInfo( writer );
            }
            else
            {
                WriteXenonSgInfo( writer );
            }
            return m.ToArray();
        }

        public static string ToBase64String()
        {
            SGInfo sg;
            if (AuthToggle.Off)
            {
                //return "Auth Data is turned off!";
                sg = new SGInfo(0, 0, 0);
            }
            else
            {
                sg = SGInfo.Current;
            }

            return sg.ConstructBase64String();
        }

        public string ConstructBase64String()
        {
            MemoryStream m = new MemoryStream(400);
            BinaryWriter w = new BinaryWriter(m);
            w.Write(HTTPAuthData.HTTP_HEADER_AUTH_DATA_VERSION);
            w.Write(_ipportI);
            w.Write(_ipaI);
            w.Write(_liNonce);

            // Always do v3 for back-compat purposes
            w.Write(ConstructAuthData(XONLINE_XENON_AUTHDATA_VERSION));

            // Append the differential to the end for modern consumers
            if (_supportedHttpAuthDataVersion > XONLINE_XENON_AUTHDATA_VERSION)
            {
                if (wAuthDataVersion == XONLINE_XENON2_AUTHDATA_VERSION)
                {
                    WriteAuthDataV4V3Diff(w);
                }
            }

            return Convert.ToBase64String(m.ToArray());
        }

        public ushort OverrideMajorVersion
        {
            get { return wMajorVersion; }
            set { wMajorVersion = value; }
        }

        public ushort OverrideMinorVersion
        {
            get { return wMinorVersion; }
            set { wMinorVersion = value; }
        }

        public ushort OverrideBuildNumber
        {
            get { return wBuildNumber; }
            set { wBuildNumber = value; }
        }

        public ushort OverrideQFENumber
        {
            get { return wQFENumber; }
            set { wQFENumber = value; }
        }


        public uint OverrideTitleID
        {
            get { return dwTitleID; }
            set { dwTitleID = value; }
        }

        public uint OverrideTitleVersion
        {
            get { return dwTitleVersion; }
            set { dwTitleVersion = value; }
        }

        public uint OverrideTitleRegion
        {
            get { return dwTitleRegion; }
            set { dwTitleRegion = value; }
        }

        public uint OverrideConsoleRegion
        {
            get { return dwConsoleRegion; }
            set { dwConsoleRegion = value; }
        }

        public uint OverrideMediaID
        {
            get { return dwMediaID; }
            set { dwMediaID = value; }
        }

        public ushort OverrideLanguageID
        {
            get { return wLanguageID; }
            set { wLanguageID = value; }
        }

        public uint OverrideAuthDataFlags
        {
            get { return dwAuthDataFlags; }
            set { dwAuthDataFlags = value; }
        }

        public ushort OverrideNumPrivileges
        {
            get { return wNumPrivileges; }
            set { wNumPrivileges = value; }
        }

        public uint[] OverridePrivileges
        {
            get { return dwPrivileges; }
            set { dwPrivileges = value; }
        }

        public uint[,] OverrideUserPrivileges
        {
            get { return dwUserPrivileges; }
            set { dwUserPrivileges = value; }
        }

        public ulong OverrideXboxID
        {
            get { return qwXboxID; }
            set { qwXboxID = value; }
        }

        public byte[] OverrideKey
        {
            get { return key; }
            set { key = value; }
        }

        public uint[] OverrideAltTitleID
        {
            get { return dwAltTitleID; }
            set { dwAltTitleID = value; }
        }

        public XUIDAndTrust[] OverrideXUsers
        {
            get { return xUsers; }
            set { xUsers = value; }
        }

        public uint[] OverrideServiceIds
        {
            get { return dwServiceIds; }
            set { dwServiceIds = value; }
        }

        public float OverrideConsoleTrustRating
        {
            get { return fltConsoleTrustRating; }
            set { fltConsoleTrustRating = value; }
        }

    }
}

