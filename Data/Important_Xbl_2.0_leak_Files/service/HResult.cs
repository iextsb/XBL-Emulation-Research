//
// HResult.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Managed HResult class, and constant HResult definitions
// used within Xbox Live.
//

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Xml;
using System.Xml.Serialization;
using System.Xml.Schema;

namespace xonline.common.service
{

    // list of services as defined in xonline.x
    [ComVisible(false)]
    public enum XOService
    {
        InvalidService    = 0,
        PresNotification  = 1,
        StringService     = 2,
        Auto_Update       = 3,
        Base_Subscription = 4,
        User_Account      = 5,
        Matchmaking       = 6,
        Stats             = 7,
        Feedback          = 8,
        Billing_Offering  = 9,
        Lists             = 10,
        Tou               = 11,
        Signature_Server  = 12,
        Query             = 13,
        Name_Resolution   = 14,
        Storage           = 15,
        Arbitration       = 16,
        Cron              = 17,
        MessagingService  = 18,
        Teams             = 19,
        NatDetection      = 20,
        DRM               = 21,
        Massive           = 22,
        PCLocator         = 23,
        Crypto            = 24,
        Liveinfo          = 25,
        Connection_Server = 26,
        Ratings           = 27,
        TestFD            = 28,
        Sts               = 29,
        Reflector         = 30,
        SocialQuery       = 31,
        Vortex            = 32,
        XSts              = 33,
        Profile           = 34,
        Progress          = 35,
        MaxService        = 35      // update this const while adding new services
    }

    /// <summary>
    /// Constants required for Win32 Error conversion to Hresults.
    /// Add new constants required for Win32 errors here.
    /// </summary>
    [ComVisible(false)]
    public static class Win32ErrorCode
    {
        /// <summary>
        /// Picked up from winerror.h in the platform sdk
        /// </summary>
        ///
        public enum Codes
        {
        ERROR_USER_EXISTS = 1316,
        ERROR_NO_SUCH_USER = 1317
        }

        private const uint WIN32_FACILITY_PREFIX = 0x80070000;

        public static HResult GetHResult(Codes code)
        {
            return GetHResult((int)code);
        }

        /// <summary>
        /// Keep this private for now since it takes any uint
        /// Be mindful that during the int to uint promotion for less than zero values
        /// a simple conversion to HResult may lead to FACILITY_NULL in most cases.
        /// </summary>
        /// <param name="code"></param>
        /// <returns></returns>
        private static HResult GetHResult(int code)
        {
            return ( code < 0 ? ((uint)code) : (uint)(WIN32_FACILITY_PREFIX | ((uint)code & 0x0000ffff)) );
        }

        static Win32ErrorCode()
        {
            HResult.AddConstsAsHResults(typeof(Codes), o => GetHResult((int)o));
        }
    }

    public partial struct HResult : IEquatable<HResult>, IXmlSerializable
    {
        //
        //
        // NOTE: These defines should be a superset of everything defined in XONLINE.X which are exposed to the client
        //
        //


        //
        // standard HRESULTS
        //
        public const uint S_OK                      = 0x0;
        public const uint S_FALSE                   = 0x1;
        public const uint E_FAIL                    = 0x80004005;
        public const uint E_INVALIDARG              = 0x80070057;
        public const uint E_ABORT                   = 0x80004004;
        public const uint E_INVALID_DATA            = 0x8007000D;
        public const uint E_OUTOFMEMORY             = 0x8007000E;
        public const uint E_ACCESSDENIED            = 0x80070005;
        public const uint E_UNEXPECTED              = 0x8000FFFF;

        //
        // XOnline facility-wide HRESULTS                                            = 0x80150XXX
        //
        public const uint XONLINE_E_OVERFLOW                                         = 0x80150001;
        public const uint XONLINE_E_NO_SESSION                                       = 0x80150002;
        public const uint XONLINE_E_USER_NOT_LOGGED_ON                               = 0x80150003;
        public const uint XONLINE_E_NO_GUEST_ACCESS                                  = 0x80150004;
        public const uint XONLINE_E_NOT_INITIALIZED                                  = 0x80150005;
        public const uint XONLINE_E_NO_USER                                          = 0x80150006;
        public const uint XONLINE_E_INTERNAL_ERROR                                   = 0x80150007;
        public const uint XONLINE_E_OUT_OF_MEMORY                                    = 0x80150008;
        public const uint XONLINE_E_TASK_BUSY                                        = 0x80150009;
        public const uint XONLINE_E_SERVER_ERROR                                     = 0x8015000A;
        public const uint XONLINE_E_IO_ERROR                                         = 0x8015000B;
        public const uint XONLINE_E_BAD_CONTENT_TYPE                                 = 0x8015000C;
        public const uint XONLINE_E_USER_NOT_PRESENT                                 = 0x8015000D;
        public const uint XONLINE_E_PROTOCOL_MISMATCH                                = 0x8015000E;
        public const uint XONLINE_E_INVALID_SERVICE_ID                               = 0x8015000F;
        public const uint XONLINE_E_INVALID_REQUEST                                  = 0x80150010;
        public const uint XONLINE_E_TASK_THROTTLED                                   = 0x80150011;
        public const uint XONLINE_E_TASK_ABORTED_BY_DUPLICATE                        = 0x80150012;
        public const uint XONLINE_E_INVALID_TITLE_ID                                 = 0x80150013;
        public const uint XONLINE_E_SERVER_CONFIG_ERROR                              = 0x80150014;
        public const uint XONLINE_E_END_OF_STREAM                                    = 0x80150015;
        public const uint XONLINE_E_ACCESS_DENIED                                    = 0x80150016;
        public const uint XONLINE_E_GEO_DENIED                                       = 0x80150017;
        public const uint XONLINE_E_UNSUPPORTED_METHOD                               = 0x80150018; // XRL has wiredata request for an old/deprecated API-call received from new flash/client (or viceversa)
        public const uint XONLINE_E_RESOURCE_UNAVAILABLE                             = 0x80150019; // FastFail blocked the call
        public const uint XONLINE_E_AUTHDATA_MISMATCH                                = 0x80150020; // values in authdata don't match those in request
        public const uint XONLINE_E_ACCESS_TOKEN_ERROR                               = 0x80150021; // generic AccessToken error
        public const uint XONLINE_E_HEALTH_ERROR                                     = 0x80150022; // non-specific (catch all) health error
        public const uint XONLINE_E_RESPONSE_ERROR                                   = 0x80150023; // non-specific (catch all) response error
        public const uint XONLINE_E_ACTIVE_AUTH_ERROR                                = 0x80150024; // non-specific (catch all) active auth error
        public const uint XONLINE_E_MULTIPLE_USERS                                   = 0x80150025; // received multiple users when only one is expected
        public const uint XONLINE_E_CALL_SOURCE_INVALID                              = 0x80150026;
        public const uint XONLINE_E_DECRYPTION_ERROR                                 = 0x80150027; // error decrypting incoming request
        public const uint XONLINE_E_DESERIALIZATION_ERROR                            = 0x80150028; // error deserializing incoming request
        public const uint XONLINE_E_SERVICE_KEY_ERROR                                = 0x80150029; // error accessing service key (generic, look for inner exception, hr)
        public const uint XONLINE_E_MASTER_KEY_ERROR                                 = 0x80150030; // error accessing master key (generic, look for inner exception, hr)
        public const uint XONLINE_E_USER_NOT_FOUND                                   = 0x80150031; // user not found in t_users 
        public const uint XONLINE_E_MACHINE_NOT_FOUND                                = 0x80150032; // user not found in t_machines 

        //
        // SQL errors of various sorts                                               = 0x801501xx
        //
        public const uint XONLINE_E_DATABASE_ERROR                                   = 0x80150100; // unspecified database error
        public const uint XONLINE_E_DATABASE_EXECUTE_ERROR                           = 0x80150101; // database query failed, typically a sql exception
        public const uint XONLINE_E_DATABASE_RESULT_ERROR                            = 0x80150102; // too many, too few results, or unexpected return value
        public const uint XONLINE_E_DATABASE_TRANSACTION_ERROR                       = 0x80150103; // transaction operation has no transaction
        public const uint XONLINE_E_DATABASE_PARAMETER_NOT_FOUND                     = 0x80150104; // parameter name not found in GetXxxParameter
        public const uint XONLINE_E_DATABASE_DEADLOCK                                = 0x80150105; // sql detected a deadlock and terminated call
        public const uint XONLINE_E_DATABASE_PARAMETER_INVALID                       = 0x80150106; // failed sproc specific parameter validation
        public const uint XONLINE_E_DATABASE_FOREIGN_KEY_VIOLATION                   = 0x80150107; // a SQL operation would have resulted in a foreign key exception
        public const uint XONLINE_E_DATABASE_DUPLICATE_KEY                           = 0x80150108; // duplicate primary or unique key
        public const uint XONLINE_E_DATABASE_TIMEOUT                                 = 0x80150109; // what it says, the query did not response within a specified time

        //
        // XOnlineLogon HRESULTS                                                     = 0x80151XXX
        //
        // Failures from XOnlineLogon                                                = 0x801510XX
        public const uint XONLINE_E_LOGON_NO_NETWORK_CONNECTION                      = 0x80151000;

        // XOnlineLogon task successful return states
        public const uint XONLINE_S_LOGON_CONNECTION_ESTABLISHED                     = 0x001510F0;

        // XOnlineLogon task failure return values
        public const uint XONLINE_E_LOGON_CANNOT_ACCESS_SERVICE                      = 0x80151001;
        public const uint XONLINE_E_LOGON_UPDATE_REQUIRED                            = 0x80151002;
        public const uint XONLINE_E_LOGON_SERVERS_TOO_BUSY                           = 0x80151003;
        public const uint XONLINE_E_LOGON_CONNECTION_LOST                            = 0x80151004;
        public const uint XONLINE_E_LOGON_KICKED_BY_DUPLICATE_LOGON                  = 0x80151005;
        public const uint XONLINE_E_LOGON_INVALID_USER                               = 0x80151006;
        public const uint XONLINE_E_LOGON_FLASH_UPDATE_REQUIRED                      = 0x80151007;
        public const uint XONLINE_E_LOGON_TITLE_ACTIVATION_REQUIRED                  = 0x80151008;
        public const uint XONLINE_E_LOGON_USER_TITLE_ACTIVATION_REQUIRED             = 0x80151009;
        public const uint XONLINE_E_LOGON_OTHER_TITLE_ACTIVATED                      = 0x8015100A;
        public const uint XONLINE_E_LOGON_SG_CONNECTION_TERMINATED                   = 0x8015100B;
        public const uint XONLINE_E_LOGON_SG_CONNECTION_TIMEDOUT                     = 0x8015100C;
        public const uint XONLINE_E_LOGON_SG_CONNECTION_RESET                        = 0x8015100D;
        public const uint XONLINE_E_LOGON_SG_CONNECTION_FAILED                       = 0x8015100E;
        public const uint XONLINE_E_LOGON_USER_NOT_TRUSTED                           = 0x8015100F;
        public const uint XONLINE_E_LOGON_USER_RPS_EXPIRED                           = 0x80151010;
        public const uint XONLINE_E_LOGON_PPLOGIN_PASSWORD_PROBLEM                   = 0x80151011;
        public const uint XONLINE_E_LOGON_PPLOGIN_VERIFICATION_REQUIRED              = 0x80151012;
        public const uint XONLINE_E_LOGON_USER_UNKNOWN_TRUST                         = 0x80151013;
        public const uint XONLINE_E_LOGON_PPLOGIN_MISMATCH                           = 0x80151014;
        public const uint XONLINE_E_LOGON_SETTINGS_SYNC_FAILED                       = 0x80151015;
        public const uint XONLINE_E_LOGON_SETTINGS_SYNC_CONFLICT                     = 0x80151016;
        public const uint XONLINE_E_LOGON_BLOCKED_BY_CURFEW                          = 0x80151017;

        // Accidentally used in XONLINE_E_ACCOUNTS_XXX                               = 0x8015102A
        // Accidentally used in XONLINE_E_ACCOUNTS_XXX                               = 0x8015102B
        // Accidentally used in XONLINE_E_ACCOUNTS_XXX                               = 0x8015102C
        // Accidentally used in XONLINE_E_ACCOUNTS_XXX                               = 0x8015102D
        // Accidentally used in XONLINE_E_ACCOUNTS_XXX                               = 0x8015102E
        // Accidentally used in XONLINE_E_ACCOUNTS_XXX                               = 0x8015102F
        // Accidentally used in XONLINE_E_ACCOUNTS_XXX                               = 0x80151030
        // Accidentally used in XONLINE_E_ACCOUNTS_XXX                               = 0x80151031
        // Accidentally used in XONLINE_E_ACCOUNTS_XXX                               = 0x80151032

        // Failures from XOnlineSilentLogon
        public const uint XONLINE_E_SILENT_LOGON_DISABLED                            = 0x80151080;
        public const uint XONLINE_E_SILENT_LOGON_NO_ACCOUNTS                         = 0x80151081;
        public const uint XONLINE_E_SILENT_LOGON_PASSCODE_REQUIRED                   = 0x80151082;

        // Service errors after XOnlineLogon task completion                         = 0x801511XX
        public const uint XONLINE_E_LOGON_SERVICE_NOT_REQUESTED                      = 0x80151100;
        public const uint XONLINE_E_LOGON_SERVICE_NOT_AUTHORIZED                     = 0x80151101;
        public const uint XONLINE_E_LOGON_SERVICE_TEMPORARILY_UNAVAILABLE            = 0x80151102;

        // User warnings after XOnlineLogon task completion                          = 0x801512XX
        public const uint XONLINE_S_LOGON_USER_HAS_MESSAGE                           = 0x001512F0;
        public const uint XONLINE_S_LOGON_USER_MESSAGE_ENUMERATION_NEEDED            = 0x001512F1;

        // User errors after XOnlineLogon task completion
        public const uint XONLINE_E_LOGON_USER_ACCOUNT_REQUIRES_MANAGEMENT           = 0x80151200;

        // XOnlineChangeLogonUsers task successful return states                     = 0x801513XX
        public const uint XONLINE_S_LOGON_COMMIT_USER_CHANGE                         = 0x001513F0;
        public const uint XONLINE_S_LOGON_USER_CHANGE_COMPLETE                       = 0x001513F1;

        // XOnlineChangeLogonUsers task failure return values
        public const uint XONLINE_E_LOGON_CHANGE_USER_FAILED                         = 0x80151300;

        // Other generic auth related errors                                         = 0x801518XX
        public const uint XONLINE_E_LOGON_MU_NOT_MOUNTED                             = 0x80151800;
        public const uint XONLINE_E_LOGON_MU_IO_ERROR                                = 0x80151801;
        public const uint XONLINE_E_LOGON_NOT_LOGGED_ON                              = 0x80151802;


        // XKDC client errors (error codes ranging from 80151901-8015191A)
        public const uint XONLINE_E_LOGON_NO_IP_ADDRESS                              = 0x80151901;
        public const uint XONLINE_E_LOGON_NO_DNS_SERVICE                             = 0x80151902;
        public const uint XONLINE_E_LOGON_DNS_LOOKUP_FAILED                          = 0x80151903;
        public const uint XONLINE_E_LOGON_DNS_LOOKUP_TIMEDOUT                        = 0x80151904;
        public const uint XONLINE_E_LOGON_INVALID_XBOX_ONLINE_INFO                   = 0x80151905;
        public const uint XONLINE_E_LOGON_MACS_FAILED                                = 0x80151906;
        public const uint XONLINE_E_LOGON_MACS_TIMEDOUT                              = 0x80151907;
        public const uint XONLINE_E_LOGON_AUTHENTICATION_FAILED                      = 0x80151908;
        public const uint XONLINE_E_LOGON_AUTHENTICATION_TIMEDOUT                    = 0x80151909;
        public const uint XONLINE_E_LOGON_AUTHORIZATION_FAILED                       = 0x8015190A;
        public const uint XONLINE_E_LOGON_AUTHORIZATION_TIMEDOUT                     = 0x8015190B;
        public const uint XONLINE_E_LOGON_XBOX_ACCOUNT_INVALID                       = 0x8015190C;
        public const uint XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED                        = 0x8015190D;
        public const uint XONLINE_E_LOGON_SG_SERVICE_FAILED                          = 0x8015190E;
        public const uint XONLINE_E_LOGON_PRESENCE_SERVICE_FAILED                    = 0x8015190F;
        public const uint XONLINE_E_LOGON_PRESENCE_SERVICE_TIMEDOUT                  = 0x80151910;
        public const uint XONLINE_E_LOGON_TIMEDOUT                                   = 0x80151911;
        public const uint XONLINE_E_LOGON_UNKNOWN_TITLE                              = 0x80151912;
        public const uint XONLINE_E_LOGON_INTERNAL_ERROR                             = 0x80151913;
        public const uint XONLINE_E_LOGON_MACHINE_AUTHENTICATION_FAILED              = 0x80151914;
        public const uint XONLINE_E_LOGON_TGT_REVOKED                                = 0x80151915;
        public const uint XONLINE_E_LOGON_CACHE_MISS                                 = 0x80151916;
        public const uint XONLINE_E_LOGON_NOT_UPNP_NAT                               = 0x80151917;
        public const uint XONLINE_E_LOGON_INCONCLUSIVE_UPNP_NAT                      = 0x80151918;
        public const uint XONLINE_E_LOGON_UPNP_NAT_HARD_FAILURE                      = 0x80151919;
        public const uint XONLINE_E_LOGON_UPNP_PORT_UNAVAILABLE                      = 0x8015191A;
        public const uint XONLINE_E_LOGON_PPLOGIN_OFFLINE                            = 0x8015191B;
        public const uint XONLINE_E_LOGON_KERBEROS_BIND_FAILURE                      = 0x8015191C;
        public const uint XONLINE_E_LOGON_LIVE_PORT_UNAVAILABLE                      = 0x8015191D;
        public const uint XONLINE_E_LOGON_LIVE_PORT_OVERRIDE_UNAVAILABLE             = 0x8015191E;
        public const uint XONLINE_E_LOGON_SG_SERVICE_NIC_MISMATCH                    = 0x8015191F;
        public const uint XONLINE_E_LOGON_WLID_XUID_MISMATCH                         = 0x80151920;
        public const uint XONLINE_E_LOGON_SU_MANIFEST_MISMATCH                       = 0x80151921;
        public const uint XONLINE_E_LOGON_SU_FLASH_MISMATCH                          = 0x80151922;
        public const uint XONLINE_E_LOGON_SYSTEM_UPDATE_REQUIRED                     = 0x80151923;
        public const uint XONLINE_E_LOGON_UPDATE_NOT_PROPPED                         = 0x80151924;
        public const uint XONLINE_E_LOGON_LIVEHIVE_FAILED                            = 0x80151925;
        public const uint XONLINE_E_LOGON_INVALID_CONSOLE_ID                         = 0x80151926;
        public const uint XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED_TEMP                   = 0x80151927;
        public const uint XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED_REPAIR                 = 0x80151928;
        public const uint XONLINE_E_LOGON_DUPLICATE_CONSOLE_ID                       = 0x80151929;
        public const uint XONLINE_E_LOGON_MISSING_CONSOLE_ID                         = 0x8015192A;
        public const uint XONLINE_E_LOGON_XBOX_ACCOUNT_TITLE_BANNED                  = 0x8015192B;
        public const uint XONLINE_E_LOGON_XBOX_ACCOUNT_TITLE_BANNED_TEMP             = 0x8015192C;

        //
        // Presence/Notification HRESULTS                                            = 0x801520XX
        //
        public const uint XONLINE_E_NOTIFICATION_ERROR                               = 0x80152000;
        public const uint XONLINE_E_NOTIFICATION_SERVER_BUSY                         = 0x80152001;
        public const uint XONLINE_E_NOTIFICATION_LIST_FULL                           = 0x80152002;
        public const uint XONLINE_E_NOTIFICATION_BLOCKED                             = 0x80152003;
        public const uint XONLINE_E_NOTIFICATION_FRIEND_PENDING                      = 0x80152004;
        public const uint XONLINE_E_NOTIFICATION_FLUSH_TICKETS                       = 0x80152005;
        public const uint XONLINE_E_NOTIFICATION_TOO_MANY_REQUESTS                   = 0x80152006;
        public const uint XONLINE_E_NOTIFICATION_USER_ALREADY_EXISTS                 = 0x80152007;
        public const uint XONLINE_E_NOTIFICATION_USER_NOT_FOUND                      = 0x80152008;
        public const uint XONLINE_E_NOTIFICATION_OTHER_LIST_FULL                     = 0x80152009;
        public const uint XONLINE_E_NOTIFICATION_SELF                                = 0x8015200A;
        public const uint XONLINE_E_NOTIFICATION_SAME_TITLE                          = 0x8015200B;
        public const uint XONLINE_E_NOTIFICATION_NO_TASK                             = 0x8015200C;
        public const uint XONLINE_E_NOTIFICATION_NO_DATA                             = 0x8015200D;
        public const uint XONLINE_E_NOTIFICATION_NO_PEER_SUBSCRIBE                   = 0x0015200E;
        public const uint XONLINE_E_NOTIFICATION_THREAD_ERROR                        = 0x8015200F; // thread wait timeout
        public const uint XONLINE_E_NOTIFICATION_STATE_ERROR                         = 0x80152010;
        public const uint XONLINE_S_NOTIFICATION_NO_PEER_SUBSCRIBE                   = 0x0015200E;

        //
        // Errors returned by Teams                                                  = 0x801521XX
        //
        public const uint XONLINE_E_TEAMS_SERVER_BUSY                                = 0x80152100;
        public const uint XONLINE_E_TEAMS_TEAM_FULL                                  = 0x80152101;
        public const uint XONLINE_E_TEAMS_MEMBER_PENDING                             = 0x80152102;
        public const uint XONLINE_E_TEAMS_TOO_MANY_REQUESTS                          = 0x80152103;
        public const uint XONLINE_E_TEAMS_USER_ALREADY_EXISTS                        = 0x80152104;
        public const uint XONLINE_E_TEAMS_USER_NOT_FOUND                             = 0x80152105;
        public const uint XONLINE_E_TEAMS_USER_TEAMS_FULL                            = 0x80152106;
        public const uint XONLINE_E_TEAMS_SELF                                       = 0x80152107;
        public const uint XONLINE_E_TEAMS_NO_TASK                                    = 0x80152108;
        public const uint XONLINE_E_TEAMS_TOO_MANY_TEAMS                             = 0x80152109;
        public const uint XONLINE_E_TEAMS_TEAM_ALREADY_EXISTS                        = 0x8015210A;
        public const uint XONLINE_E_TEAMS_TEAM_NOT_FOUND                             = 0x8015210B;
        public const uint XONLINE_E_TEAMS_INSUFFICIENT_PRIVILEGES                    = 0x8015210C;
        public const uint XONLINE_E_TEAMS_NAME_CONTAINS_BAD_WORDS                    = 0x8015210D;
        public const uint XONLINE_E_TEAMS_DESCRIPTION_CONTAINS_BAD_WORDS             = 0x8015210E;
        public const uint XONLINE_E_TEAMS_MOTTO_CONTAINS_BAD_WORDS                   = 0x8015210F;
        public const uint XONLINE_E_TEAMS_URL_CONTAINS_BAD_WORDS                     = 0x80152110;
        public const uint XONLINE_E_TEAMS_NOT_A_MEMBER                               = 0x80152111;
        public const uint XONLINE_E_TEAMS_NO_ADMIN                                   = 0x80152112;

        // errors returned by XUSER                                                  = 0x801522XX
        public const uint XONLINE_E_XUSER_ERROR                                      = 0x80152200;
        public const uint XONLINE_E_XUSER_KEY_NOT_FOUND                              = 0x80152201;
        public const uint XONLINE_E_XUSER_KEY_DECRYPTION_ERROR                       = 0x80152202;

        //
        // XBOS HRESULTS                                                             = 0x801530XX + 0x801531XX
        //
        public const uint XOFF_E_BAD_REQUEST                                         = 0x80153001;
        public const uint XOFF_E_INVALID_USER                                        = 0x80153002;
        public const uint XOFF_E_INVALID_OFFER_ID                                    = 0x80153003;
        public const uint XOFF_E_INELIGIBLE_FOR_OFFER                                = 0x80153004;
        public const uint XOFF_E_OFFER_EXPIRED                                       = 0x80153005;
        public const uint XOFF_E_SERVICE_UNREACHABLE                                 = 0x80153006;
        public const uint XOFF_E_PURCHASE_BLOCKED                                    = 0x80153007;
        public const uint XOFF_E_PURCHASE_DENIED                                     = 0x80153008;
        public const uint XOFF_E_BILLING_SERVER_ERROR                                = 0x80153009;
        public const uint XOFF_E_OFFER_NOT_CANCELABLE                                = 0x8015300A;
        public const uint XOFF_E_NOTHING_TO_CANCEL                                   = 0x8015300B;
        public const uint XOFF_E_ALREADY_OWN_MAX                                     = 0x8015300C;
        public const uint XOFF_E_NO_CHARGE                                           = 0x8015300D;
        public const uint XOFF_E_PERMISSION_DENIED                                   = 0x8015300E;
        public const uint XOFF_E_INVALID_PRODUCT                                     = 0x8015300F;

        public const uint XONLINE_E_BILLING_ERROR                                    = 0x80153000;  // server received incorrectly formatted request
        public const uint XONLINE_E_OFFERING_BAD_REQUEST                             = 0x80153001;  // server received incorrectly formatted request
        public const uint XONLINE_E_OFFERING_INVALID_USER                            = 0x80153002;  // cannot find account for this user
        public const uint XONLINE_E_OFFERING_INVALID_OFFER_ID                        = 0x80153003;  // offer does not exist
        public const uint DEPRECATED_XONLINE_E_OFFERING_INELIGIBLE_FOR_OFFER         = 0x80153004;  // )] private /title not allowed to purchase offer
        public const uint XONLINE_E_OFFERING_OFFER_EXPIRED                           = 0x80153005;  // offer no longer available
        public const uint XONLINE_E_OFFERING_SERVICE_UNREACHABLE                     = 0x80153006;  // apparent connectivity problems
        public const uint XONLINE_E_OFFERING_PURCHASE_BLOCKED                        = 0x80153007;  // this user is not allowed to make purchases
        public const uint XONLINE_E_OFFERING_PURCHASE_DENIED                         = 0x80153008;  // this user's payment is denied by billing provider
        public const uint XONLINE_E_OFFERING_BILLING_SERVER_ERROR                    = 0x80153009;  // nonspecific billing provider error
        public const uint XONLINE_E_OFFERING_OFFER_NOT_CANCELABLE                    = 0x8015300A;  // either this offer doesn't exist, or it's marked as un-cancelable
        public const uint XONLINE_E_OFFERING_NOTHING_TO_CANCEL                       = 0x8015300B;  // this user doesn't have one of these anyways
        public const uint XONLINE_E_OFFERING_ALREADY_OWN_MAX                         = 0x8015300C;  // this user already owns the maximum allowed
        public const uint XONLINE_E_OFFERING_NO_CHARGE                               = 0x8015300D;  // this is a free offer; no purchase is necessary
        public const uint XONLINE_E_OFFERING_PERMISSION_DENIED                       = 0x8015300E;  // permission denied
        public const uint XONLINE_E_OFFERING_NAME_TAKEN                              = 0x8015300F;  // Name given to XOnlineVerifyNickname is taken (dosen't vet)
        public const uint XONLINE_E_OFFERING_BASE_OFFER_NOT_CANCELABLE               = 0x80153010;  // Base subscription not cancelable due to dependent subscriptions
        public const uint XONLINE_E_AUTOUPD_MACHINE_BLOCKED                          = 0x80153011;  // No autoupd referrals given because machine puid is blocked
        public const uint XONLINE_E_OFFERING_INVALID_OFFER_TYPE                      = 0x80153012;  // PurchaseSubscription called with non-subscription offer or PurchaseContent called with non-content offer
        public const uint XONLINE_E_OFFERING_INVALID_CONSUME_ITEMS                   = 0x80153013;  // Consume was called with an asset that had insufficient quantity owned by the user.
        public const uint XONLINE_E_MULTI_PURCHASE_INVALID_OFFER_TYPE                = 0x80153014;  // A multi purchase was requested, but not all of the offers were of the allowed type for a multi-purchase
        public const uint XONLINE_E_MULTI_PURCHASE_INVALID_PAYMENT_TYPE              = 0x80153015;  // A multi purchase was requested with an unsupported payment type
        public const uint XONLINE_E_OFFERING_PRICE_CHANGED                           = 0x80153016;  // The client expected a certain price but that price didn't match the server-defined price
        public const uint DEPRECATED_XONLINE_E_OFFERING_NOT_ACQUIRABLE               = 0x80153017;  // A purchase was attempted on a video offer which is currently not Acquirable
        public const uint XONLINE_E_PENDING_POINTS_PURCHASE                          = 0x80153018;  // A points purchase is already pending, and so a new points purchase cannot be started
        public const uint XONLINE_E_OFFERING_SUBSCRIPTION_NOT_FOUND                  = 0x80153019;  // User has no subscription for given service component or service id
        public const uint XONLINE_E_OFFERING_UNKNOWN_OFFER_TYPE                      = 0x8015301A;  // Unknown offer type.
        public const uint XONLINE_E_OFFERING_UNKNOWN_PAYMENT_TYPE                    = 0x8015301B;  // Unknown payment type.
        public const uint DEPRECATED_XONLINE_E_OFFERING_INVALID_SOURCE_MACHINE       = 0x8015301C;  // The source machine is not allowed to participate in license transfers of this type
        public const uint DEPRECATED_XONLINE_E_OFFERING_INVALID_DEST_MACHINE         = 0x8015301D;  // The destination machine is not allowed to participate in license transfers of this type
        public const uint DEPRECATED_XONLINE_S_OTHER_LICENSE_TRANSFER_FAILED         = 0x0015301E;  // Success code indicating that the license transfer succeeded for the calling user, but one or more licenses on the box belonging to other users could not be migrated.
        public const uint XONLINE_S_USER_OWNS_NO_LICENSES                            = 0x0015301F;  // Success code indicating that the license transfer aborted for the calling user because he does not own any licenses on the old console.
        public const uint XONLINE_E_MEDIA_INSTANCE_NOT_ACQUIRABLE                    = 0x80153020;  // Success code indicating that the license transfer aborted for the calling user because he does not own any licenses on the old console.
        public const uint XONLINE_E_PURCHASE_PENDING                                 = 0x80153021;  // The user has a pending purchase transaction already.  Please wait and try again later.
        public const uint XONLINE_E_OFFERING_OFFER_MISCONFIGURED                     = 0x80153022;  // offer exists but is misconfigured in some way
        public const uint XONLINE_E_OFFERING_OFFER_NOT_VISIBLE                       = 0x80153023;  // offer exists but has a visibilityDate in the future
        public const uint XONLINE_E_OFFERING_VISIBLITY_STATUS_NOT_ALLOWED            = 0x80153024;  // offer exists but has a visibilityStatusId that does not allow purchase
        public const uint XONLINE_E_OFFERING_GRANTS_NOTHING                          = 0x80153025;  // offer exists but currently grants no mediaInstances, so purchase was blocked
        public const uint XONLINE_E_OFFERING_INVALID_PAYMENT_TYPE                    = 0x80153026;  // offer does not allow the given payment type
        public const uint XONLINE_E_OFFERING_MEDIA_TYPE_MISMATCH                     = 0x80153027;  // offer media type in the catalog does not match the given media type
        public const uint XONLINE_E_MULTI_PURCHASE_INVALID_PLATFORM_TYPE             = 0x80153028;  // A multi purchase was requested from a platform type that either could not be determed or is unsupported.
        public const uint XONLINE_E_BILLING_NOT_CONNECTED                            = 0x80153029;  // connection to billing system is not configured
        public const uint XONLINE_E_OFFERING_MISSING_RESULTS                         = 0x8015302A;  // expected additional results from sproc
        public const uint XONLINE_E_OFFERING_PAYMENT_INFO_TOO_LONG                   = 0x8015302B;  // length of payment info exceeds width of database columsn
        public const uint XONLINE_E_OFFERING_MIGRATION_ERROR                         = 0x8015302C;  // error migrating xbox1 offer to xenon offer
        public const uint XONLINE_E_GEOFENCING_LOOKUP_ERROR                          = 0x8015302D;  // geofencing returned an exception during lookup
        public const uint XONLINE_E_GEOFENCING_RETURNED_NULL                         = 0x8015302E;  // returned null from IP lookup
        public const uint XONLINE_E_OFFERING_VERIFY_TOKEN_ERROR                      = 0x8015302F;  // exception while verifying token
        public const uint XONLINE_E_BILLING_USER_QUEUED                              = 0x80153030;  // operation not allowed because user is queued
        public const uint XONLINE_E_BILLING_KEY_NOT_FOUND                            = 0x80153031;  // billing provider key is not configured
        public const uint XONLINE_E_BILLING_COUNTRY_ID_NOT_FOUND                     = 0x80153032;  // invalid country id
        public const uint XONLINE_E_BILLING_LOCALE_NOT_FOUND                         = 0x80153033;  // locale not found
        public const uint XONLINE_E_BILLING_QUEUED_ACCOUNT_NOT_FOUND                 = 0x80153034;  // error loading billing queue item
        public const uint XONLINE_E_OFFERING_AUTOUPD_ERROR                           = 0x80153035;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_BANNER_LIST_ERROR                       = 0x80153036;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_CONTENT_AVAILABLE_ERROR                 = 0x80153037;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_CONTENT_DETAILS_ERROR                   = 0x80153038;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_CONTENT_ENUMERATE_ERROR                 = 0x80153039;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_CONTENT_HISTORY_ERROR                   = 0x8015303A;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_CONTENT_REFERRAL_ERROR                  = 0x8015303B;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_CONTENT_UPDATE_ERROR                    = 0x8015303C;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_ENUMERATE_GENRES_ERROR                  = 0x8015303D;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_ENUMERATE_TITLES_ERROR                  = 0x8015303E;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_FIND_MEDIA_INSTANCE_URLS_ERROR          = 0x8015303F;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_GET_TITLE_ACTIVATION_ERROR              = 0x80153040;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_GET_TITLE_DETAILS_ERROR                 = 0x80153041;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_IN_GAME_CONTENT_AVAILABLE_ERROR         = 0x80153042;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_IN_GAME_CONTENT_ENUMERATE_ERROR         = 0x80153043;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_DETAILS_ERROR                           = 0x80153044;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_DETAILS_NO_USER_ERROR                   = 0x80153045;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_SUBSCRIPTION_DETAILS_ERROR              = 0x80153046;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_CANCEL_ERROR                            = 0x80153047;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_PURCHASE_OFFERS_ERROR                   = 0x80153048;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_SUBSCRIPTION_ENUMERATE_ERROR            = 0x80153049;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_VERIFY_NICKNAME_ERROR                   = 0x8015304A;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_CONTENT_REFRESH_LICENSE_ERROR           = 0x8015304B;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_GET_POINTS_PURCHASE_STATUS_ERROR        = 0x8015304C;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_GET_REVOCATION_LIST_ERROR               = 0x8015304D;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_OFFER_PURCHASE_ERROR                    = 0x8015304E;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_PURCHASE_MUSIC_ERROR                    = 0x8015304F;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_CREATE_CERTIFICATE_ERROR                = 0x80153050;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_PURCHASE_GAMERTAG_ERROR                 = 0x80153051;  // non-specific (catch all) api error
        public const uint XONLINE_E_BILLING_PAYMENT_INFO_NOT_FOUND_ERROR             = 0x80153052;  // payment info not found
        public const uint XONLINE_E_BILLING_FRIENDLY_NAME_NOT_FOUND_ERROR            = 0x80153053;  // friendly name not found
        public const uint XONLINE_E_BILLING_CANNOT_SPECIFY_ANNIVERSARY_DATE_ERROR    = 0x80153054;  // anniversary date was specified
        public const uint XONLINE_E_BILLING_CANNOT_SPECIFY_ACCOUNT_ID_ERROR          = 0x80153055;  // account id was specified
        public const uint XONLINE_E_BILLING_CANNOT_SPECIFY_PAYMENT_ID_ERROR          = 0x80153056;  // payment instrument id was specified
        public const uint XONLINE_E_BILLING_AREA_CODE_NOT_FOUND_ERROR                = 0x80153057;  // area code not found
        public const uint XONLINE_E_BILLING_PHONE_NUMBER_NOT_FOUND_ERROR             = 0x80153058;  // phone number not found
        public const uint XONLINE_E_BILLING_ADDRESS_NOT_FOUND_ERROR                  = 0x80153059;  // address not found
        public const uint XONLINE_E_BILLING_ACCOUNT_HOLDER_NAME_NOT_FOUND_ERROR      = 0x8015305A;  // account holder name not found
        public const uint XONLINE_E_BILLING_ACCOUNT_NUMBER_NOT_FOUND_ERROR           = 0x8015305B;  // account number not found
        public const uint XONLINE_E_BILLING_EXPIRATION_DATE_NOT_FOUND_ERROR          = 0x8015305C;  // expiration date not found
        public const uint XONLINE_E_BILLING_BAD_CREDIT_CARD_TYPE_ERROR               = 0x8015305D;  // bad credit card type
        public const uint XONLINE_E_BILLING_BRANCH_CODE_NOT_FOUND_ERROR              = 0x8015305E;  // expiration date not found
        public const uint XONLINE_E_BILLING_EXTERNAL_REFERENCE_ID_NOT_FOUND          = 0x8015305F;  // external reference id not found
        public const uint XONLINE_E_BILLING_WHOLESALE_PARTNER_NOT_FOUND              = 0x80153060;  // wholesale partner id not found
        public const uint XONLINE_E_BILLING_ENCRYPTED_PASSWORD_NOT_FOUND             = 0x80153061;  // encrypted password id not found
        public const uint XONLINE_E_BILLING_STREET_1_NOT_FOUND_ERROR                 = 0x80153062;  // street 1 id not found
        public const uint XONLINE_E_BILLING_CITY_NOT_FOUND_ERROR                     = 0x80153063;  // city id not found
        public const uint XONLINE_E_BILLING_COUNTRY_CODE_NOT_FOUND_ERROR             = 0x80153064;  // country code not found
        public const uint XONLINE_E_BILLING_CHILD_CONTENT_PURCHASE_NOT_ALLOWED       = 0x80153065;  // child accounts not allowed to purchase content in the user's country
        public const uint XONLINE_E_BILLING_CALCULATE_TAX_ERROR                      = 0x80153066;  // non-specific error calling SCS CalculateTax
        public const uint XONLINE_E_BILLING_SUBMIT_ORDER_ERROR                       = 0x80153067;  // non-specific error calling SCS SubmitOrder
        public const uint XONLINE_E_BILLING_SCS_SQL_TRANSACTION_FAILED               = 0x80153068;  // a SQL transaction failed during an SCS SubmitOrder purchase
        public const uint XONLINE_E_BILLING_SCS_TRANSACTION_NOT_FOUND                = 0x80153069;  // the SCS SubmitOrder tracking guid could not be found
        public const uint XONLINE_E_BILLING_SCS_TRANSACTION_CANCELLED                = 0x8015306A;  // the SCS SubmitOrder tracking guid has already been cancelled
        public const uint XONLINE_E_BILLING_SCS_TRANSACTION_UNEXPECTED_STATE         = 0x8015306B;  // the SCS SubmitOrder tracking guid was found with an unexpected status id
        public const uint XONLINE_E_BILLING_CHILD_OFFER_PURCHASE_NOT_ALLOWED         = 0x8015306C;  // child accounts not allowed to purchase offer in user's country
        public const uint XONLINE_E_OFFERING_ASSET_CONSUME_ERROR                     = 0x8015306D;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_ASSET_ENUMERATE_ERROR                   = 0x8015306E;  // non-specific (catch all) api error
        public const uint XONLINE_E_OFFERING_SIGN_ASSETS_ERROR                       = 0x8015306F;  // non-specific (catch all) api error
        public const uint XONLINE_E_BILLING_FINBUS_MISSING_XNA_CREATOR_ID_ERROR      = 0x80153070;  // Media purchased is of type XNA Community Game but catalog looking did not find an XNA Creator Id
        public const uint XONLINE_E_BILLING_CTP_COMMUNICATION_ERROR                  = 0x80153075;  // Error raised when we communication exception is received from CTP
        public const uint XONLINE_E_BILLING_CTP_VALIDATION_RENEWAL_ERROR             = 0x80153076;   //Renewal Path Error
        public const uint XONLINE_E_BILLING_CTP_INVALIDRESPONSE                      = 0x80153077;   //Multiple nodes returned for Purchase call.Should not be happening.
        public const uint XONLINE_E_BILLING_CTP_AUTHORIZATION                        = 0x80153078;   //CTP Auth error
        public const uint XONLINE_E_BILLING_CTP_INVALID_PAYMENT                      = 0x80153079;   //Payment instrument errors
        public const uint XONLINE_E_BILLING_CTP_INVALID_TRACKING_GUID                = 0x8015307A;   //Invalid Tracking Guid
        public const uint XONLINE_E_BILLING_CTP_INVALID_PAYMENTPROVIDER              = 0x8015307B;   //Invalid Payment Provider
        public const uint XONLINE_E_BILLING_CTP_INVALID_CALLINGPARTNER               = 0x8015307C;   //Invalid Calling partner
        public const uint XONLINE_E_BILLING_CTP_INVALID_ITEM                         = 0x8015307D;   //Invalid Purchase Item passed
        public const uint XONLINE_E_BILLING_CTP_INVALID_TRANSACTIONSTATUS            = 0x8015307E;   //Invalid Transaction status
        public const uint XONLINE_E_BILLING_CTP_UNKNOWN                              = 0x8015307F;   //Unknown Error
        public const uint XONLINE_E_BILLING_CTP_INVALID_OFFER_NOTFOUND               = 0x80153080;   //OfferId not found for Billing OfferId
        public const uint XONLINE_E_BILLING_CTP_NOTSUPPORTED_MEDIATYPE               = 0x80153081;   //Mediatype not supported
        public const uint XONLINE_E_BILLING_CTP_INVALID_TOKEN                        = 0x80153082;   //Token is invalid
        public const uint XONLINE_E_BILLING_CTP_INVALID_SUB_OFFER_COUNT              = 0x80153083;   //More than one offer found for subscription purchase
        public const uint XONLINE_E_OFFERING_GET_LEGACYOFFER_ERROR                   = 0x80153084;   //Error encountered looking up legacy offerId
        public const uint XONLINE_E_OFFERING_GET_OFFERINSTANCE_ERROR                 = 0x80153085;   //Error looking up the mapping for OfferInstance and Offer
        public const uint XONLINE_E_OFFERING_INVALID_RENEWAL                         = 0x80153086;   //No renewal path existing
        public const uint XONLINE_E_OFFERING_MULTIPLE_RENEWAL                        = 0x80153087;   //Multiple renewal path existing
        public const uint XONLINE_E_BILLING_CTP_INVALID_TIMEEXTENSION                = 0x80153088;   //Time Extension passed is invalid
        public const uint XONLINE_E_BILLING_CTP_RATING_RULES_ERROR                   = 0x80153089;   //Invalid rating rules
        public const uint XONLINE_E_BILLING_CTP_INVALID_MODE                         = 0x8015308A;   //CTP Convert mode is invalid.Renewal not supported
        public const uint XONLINE_E_BILLING_CTP_NO_RETRYABLE_PURCHASE                = 0x8015308B;   //No retryable items in CTP queue
        public const uint XONLINE_E_BILLING_CTP_TRANSACTION_NOT_FOUND                = 0x8015308C;   //No transaction found update
        public const uint XONLINE_E_BILLING_CTP_RETRY_INTERVAL_EXCEEDED              = 0x8015308D;   //Retry interval exceeded
        public const uint XONLINE_E_BILLING_CTP_TRANSACTION_SQL_ERROR                = 0x8015308E;   //Unknown SQL error
        public const uint XONLINE_E_BILLING_CTP_QUEUE_ITERATOR_ERROR                 = 0x8015308F;   //Cannot build Queue Iterator
        public const uint XONLINE_E_BILLING_CTP_QUEUE_PURCHASE_INTENT_FAILURE        = 0x80153090;   //Error creating CTP Purchase intent
        public const uint XONLINE_E_BILLING_SUBSCRIPTION_CREDIT_VALUE_MAPPING_ERROR  = 0x80153091;   //Error loading CTP SubscriptionCreditValue mapping
        public const uint XONLINE_E_BILLING_BAD_CREDIT_VALUE                         = 0x80153092;   //Negative credit value configured
        public const uint XONLINE_E_OFFERING_GET_OFFERINGGUID_ERROR                  = 0x80153093;   //Error encountered looking up mapping for legacy id to guid
        public const uint XONLINE_E_OFFERING_GET_LEGACYID_ERROR                      = 0x80153094;   //Error encountered looking up mapping for guid to legacy id
        public const uint XONLINE_E_BILLING_CTP_PARTNERCONFIG_UNKNOWN_ERROR          = 0x80153095;   // Error encountered during CTP Partner Configuration
        public const uint XONLINE_E_BILLING_CTP_INVALID_OVERRIDDEN_PRICE             = 0x80153096;   // Overridden Price is negative
        public const uint XONLINE_E_BILLING_NOUNLIST_NOT_CONFIGURED                  = 0x80153097;   // Noun List not configured for country id
        public const uint XONLINE_E_BILLING_ADJECTIVELIST_NOT_CONFIGURED             = 0x80153098;   // Adjective List not configured for country id
        public const uint XONLINE_E_OFFERING_FAMILY_TO_CLASSIC_DOWNGRADE_NOT_ALLOWED = 0x80153099;  // Family Gold users cannot purchase a Classic Gold subscription. They must wait for their subscription to expire to Silver before they can downgrade to Gold.
        public const uint XONLINE_E_BILLING_CTP_DIRECT_DEBIT_NOT_SUPPORTED           = 0x8015309A;   // Direct Debit operation like convert is not supported in Mega API
        public const uint XONLINE_E_OFFERING_FAMILY_DEPENDENT_PURCHASE_NOT_ALLOWED   = 0x8015309B;   // Family Gold dependents cannot purchase classic gold or family gold subscriptions
        public const uint XONLINE_E_OFFERING_FAMILY_CHILD_PURCHASE_NOT_ALLOWED       = 0x8015309C;   // Child/Juvenille users cannot purchase family gold subscriptions
        public const uint XONLINE_E_OFFERING_ALREADY_OWN_MAX_MACHINE                 = 0x8015309D;   // PPV offer has already been purchased within the past 24 hours on the same machine/device i.e. this user already owns the maximum allowed on the machine -- see also XONLINE_E_OFFERING_ALREADY_OWN_MAX
        public const uint XONLINE_E_OFFERING_LICENSE_AVAILABLE                       = 0x8015309E;   // There is an existing license available that has not been downloaded and acknowledged for that offer -- see also XONLINE_E_OFFERING_ALREADY_OWN_MAX
        public const uint XONLINE_E_BILLING_CTP_INVALID_PRICE                        = 0x8015309F;   //Price passed from console does not match compute only
        public const uint XONLINE_E_BILLING_INVALID_TRACKING_GUID                    = 0x801530A0;   // Transaction id passed is not valid for this API or user

        //
        // XBOS success HRESULTS                                                     = 0x001531XX
        //
        public const uint XONLINE_S_OFFERING_NEW_CONTENT                             = 0x00153101;
        public const uint XONLINE_S_OFFERING_NO_NEW_CONTENT                          = 0x00153102;

        //
        // Internal DMP HRESULTS                                                     = 0x801532XX
        //
        public const uint XONLINE_E_DMP_TRANSACTION_CANCELLED                        = 0x80153200;  // the DMP transaction was cancelled
        public const uint XONLINE_E_DMP_CANT_GRANT_LICENSE                           = 0x80153201;  // there was an error adding a row to t_licenses
        public const uint XONLINE_E_DMP_CANT_REMOVE_LICENSE                          = 0x80153202;  // there was an error removing a row from t_licenses
        public const uint XONLINE_E_DMP_CANT_MARK_PURCHASE_CANCELLED                 = 0x80153203;  // there was an error marking a DMP transaction as cancelled
        public const uint XONLINE_E_DMP_CANCEL_SUCCESSFULL                           = 0x80153204;  // the call to CancelPurchaseItem returned successfully
        public const uint XONLINE_E_DMP_CANCEL_TRANS_NOT_FOUND                       = 0x80153205;  // the call to CancelPurchaseItem returned "transaction not found"
        public const uint XONLINE_E_DMP_CANT_MARK_PURCHASE_SUCCESS                   = 0x80153206;  // there was an error marking a DMP transaction as successfull
        public const uint XONLINE_E_DMP_UNEXPECTED_STATE                             = 0x80153207;  // the DMP transaction service encountered an unexpected state
        public const uint XONLINE_E_DMP_TRANSACTION_NOT_FOUND                        = 0x80153208;  // the DMP transaction guid could not be found in the table
        public const uint XONLINE_S_DMP_TRANSACTION_ALREADY_CANCELLED                = 0x00153209;  // the DMP transaction has already been cancelled
        public const uint XONLINE_S_DMP_NO_CANCELABLE_TRANSACTIONS                   = 0x0015320A;  // there are no DMP purchase transactions to be cancelled
        public const uint XONLINE_E_DMP_CANT_MARK_PURCHASE_CANCEL_FAILED             = 0x8015320B;  // there was an error marking a DMP transaction as cancelFailed
        public const uint XONLINE_S_DMP_NO_RETRYABLE_REWARD                          = 0x0015320C;  // there are no DMP reward transactions to be retriedg
        public const uint XONLINE_E_DMP_INVALID_REWARD                               = 0x8015320D;  // the reward does not exist or is misconfigured
        public const uint XONLINE_E_DMP_SQL_TRANSACTION_FAILED                       = 0x8015320E;  // a transaction failed to complete during a DMP operation
        public const uint XONLINE_S_DMP_RETRY_INTERVAL_EXCEEDED                      = 0x0015320F;  // a transaction was moved more to failure state because the retry interval was exceeded
        public const uint XONLINE_E_DMP_E_DELEGATE_NOT_SUPPORTED                     = 0x80153210;  // delegation not supported
        public const uint XONLINE_E_DMP_E_DESTINATION_ZERO                           = 0x80153211;  // error in destination puid's account
        public const uint XONLINE_E_DMP_E_INVALID_DESTINATION_ACCOUNT                = 0x80153212;  // destination billing account is invalid
        public const uint XONLINE_E_DMP_E_MAX_BALANCE_TRANSFER_PROVISIONAL_EXCEEDED  = 0x80153213;  // transfer maximum exceeded
        public const uint XONLINE_E_DMP_E_SOURCE_TRANSFER_PUIDS_SAME                 = 0x80153214;  // source and destination puids are the same
        public const uint XONLINE_E_DMP_E_SOURCE_ZERO                                = 0x80153215;  // error in source puid's account
        public const uint XONLINE_E_DMP_E_ZERO_NEGTIVE_TRANSFER                      = 0x80153216;  // error when source has zero points in account
        public const uint XONLINE_E_DMP_E_RISK_UNEXPECTED_RESULT                     = 0x80153217;  // Unexpected error in Risk data


        //
        // Internal XBOS HRESULTS                                                    = 0x801533XX
        //
        public const uint XONLINE_S_NO_RETRYABLE_SCS_PURCHASES                       = 0x00153300;  // there are no retryable SCS::PurchaseItem transactions
        public const uint XONLINE_E_SCS_TRANSACTION_NOT_FOUND                        = 0x80153301;  // the SCS transaction guid could not be found in the table
        public const uint XONLINE_E_CONTENT_NOT_FOUND                                = 0x80153302;  // Content not found
        public const uint XONLINE_E_MACHINE_ID_NOT_FOUND                             = 0x80153303;  // Machine id not found

        // DMP-specific XBOS HRESULTS                                                = 0x801534XX

        // internal hresults
        public const uint XONLINE_E_DMP_E_STATUS_UNREGISTERED                        = 0x80153400; // User is not registered with DMP.
        public const uint XONLINE_E_DMP_E_ORIGINAL_TRANSACTION_NOT_FOUND             = 0x80153401; // The original record was not found, possibly archived
        public const uint XONLINE_E_DMP_E_DUPLICATE_EXTERNAL_ORDER_ID                = 0x80153402; // returned from OrderItems if a duplicate orderId was passed into wcmusic.  Calling GetOrderByExternalOrderId should be called to get the updated status on that transaction, if needed.  Otherwise a new externalOrderID needs to be generated.

        // hresults that the client must be able to handle
        public const uint XONLINE_E_DMP_E_UNKNOWN_ERROR                              = 0x80153410; // Generic DMP error.  See server event log for specific details about what went wrong.
        public const uint XONLINE_E_DMP_E_REQUEST_CANNOT_BE_COMPLETED                = 0x80153411; // The request cannot be completed due to user state. If the user is disabled then AddPromotionalBalance cannot be called upon that user.
        public const uint XONLINE_E_DMP_E_INSUFFICIENT_BALANCE                       = 0x80153412; // There is not sufficient balance to support this transaction
        public const uint XONLINE_E_DMP_E_MAX_BALANCE_EXCEEDED                       = 0x80153413; // The result point balance will exceed the policy max balance
        public const uint XONLINE_E_DMP_E_MAX_ACQUISITION_EXCEEDED                   = 0x80153414; // The point amount exceeds the policy max acquisition limit per transaction
        public const uint XONLINE_E_DMP_E_MAX_CONSUMPTION_EXCEEDED                   = 0x80153415; // The user consumption per period of time would exceed the policy limit
        public const uint XONLINE_E_DMP_E_NO_MORE_PROMO_POINTS                       = 0x80153416; // There are no more points to distribute for this tenant sku combination. All the promo points for this partner's promotional SKU are gone already!
        public const uint XONLINE_E_DMP_E_PROMOTION_LIMIT_LIFE_MAX                   = 0x80153417; // The promotional points user obtained would exceed the sku limit. There is a configurable per user limit on each promotion. The partner sets it in offer modeling time
        public const uint XONLINE_E_DMP_E_PROMO_EXPIRED                              = 0x80153418; // The promotional SKU has expired. The enddate for a promo is a configured limit set by the partner. If a request comes in after that configured deadline then the request is rejected
        public const uint XONLINE_E_DMP_E_MAX_ACQUISITIONPERSPAN_EXCEEDED            = 0x80153419; // User attempt to acquire more points than is allowed in a given time span
        public const uint XONLINE_E_DMP_E_TARGETTRANSFER_INITIATED_WITHIN_NO_TRANSFER_WINDOW = 0x8015341A; // TransferBalance initiated within the no transfer window for the target account
        public const uint XONLINE_E_DMP_E_COUNTRY_CODE_MISMATCH                      = 0x8015341B; // TransferBalance failed because DMP source and destination accounts are in different countries
        public const uint XONLINE_E_DMP_E_USER_REGISTERED                            = 0x8015341C; // RegisterUser called for user already registered with DMP
        public const uint XONLINE_E_DMP_E_UNKNOWNSERVER_ERROR                        = 0x8015341D; // Unknown Server Error.
        public const uint XONLINE_E_DMP_E_SYSTEM_INTERNAL_ERROR                      = 0x8015341E; // A system internal error has occurred.
        public const uint XONLINE_E_DMP_E_INVALID_SOURCE_ACCOUNT                     = 0x8015341F; // Source Account is not in Active State for the Transaction.
        public const uint XONLINE_E_DMP_E_USER_DISABLED                              = 0x80153420; // User is disabled.
        public const uint XONLINE_E_DMP_E_PROMO_POINTS_UNAVAILIABLE                  = 0x80153421; // Promo points is unavailable
        public const uint XONLINE_E_DMP_E_INVALID_SKU                                = 0x80153422; // Sku passed for DMP purchase is invalid
        public const uint XONLINE_E_DMP_E_SOURCETRANSFER_INITIATED_WITHIN_NO_TRANSFER_WINDOW = 0x80153423; // TransferBalance initiated within the no transfer window for the source account

        //
        // XCBK HRESULTS                                                             = 0x801535XX
        //
        public const uint XCBK_E_INVALID_SVC_COMPONENT                               = 0x80153500;
        public const uint XCBK_E_SUBSCRIPTION_NOT_FOUND                              = 0x80153501;
        public const uint XCBK_E_KEY_NOT_FOUND_IN_MESSAGE                            = 0x80153502;
        public const uint XCBK_E_SETTING_KEY_NOT_FOUND                               = 0x80153503;
        public const uint XCBK_E_UNAUTHORIZED_REQUEST                                = 0x80153504;
        public const uint XCBK_E_UNKNOWN_ERROR                                       = 0x80153505;
        public const uint XCBK_E_SUBSCRIPTION_ACCOUNT_MISMATCH                       = 0x80153506;

        //
        // Diet Orange HResults                                                      = 0x8015360X
        //
        public const uint XONLINE_E_ORANGE_INVALID_REQUEST                           = 0x80153601;

        // MusicNet-specific XBOS HRESULTS                                           = 0x801537XX

        public const uint XONLINE_E_MUSICNET_BEGIN_ERROR_RANGE                       = 0x80153700; // marks beginning of musicnet-related error codes

        public const uint XONLINE_E_MUSICNET_UNKNOWN_ERROR                           = 0x80153700; // Generic MusicNet error.  See server event log for specific details about what went wrong.
        public const uint XONLINE_S_MUSICNET_NO_RETRYABLE_PURCHASE_ASSETS            = 0x00153701; // no retryable MusicNet.PurchaseAssets transactions were found
        public const uint XONLINE_E_MUSICNET_TRANSACTION_NOT_FOUND                   = 0x80153702; // the transaction guid could not be found in the table
        public const uint XONLINE_E_MUSICNET_ORDERITEMS_ITEMS_WITH_ERRORS            = 0x80153703; // a musicnet.orderitems call returned a non-empty itemsWithErrors
        public const uint XONLINE_E_MUSICNET_INVALID_ORDER_ID                        = 0x80153704; // musicnet already has processed the transaction with the specified order id (209)
        public const uint XONLINE_E_MUSICNET_ACCOUNT_SUSPENDED_OR_CLOSED             = 0x80153705; // the musicnet account referenced has been suspended or is closed (424)
        public const uint XONLINE_E_MUSICNET_ACCOUNT_ALREADY_SUBSCRIBER              = 0x80153706; // the musicnet account already has an active subscription offer. (216)
        public const uint XONLINE_E_MUSICNET_INVALID_CANCEL_REQUEST                  = 0x80153707; // Invalid cancelation request.  This account is already canceled. (204)
        public const uint XONLINE_E_MUSICNET_SUBSCRIPTION_ACCOUNT_CLOSED             = 0x80153708; // Subscription account closed. (233)
        public const uint XONLINE_E_MUSICNET_INVALID_SKU_NUMBER                      = 0x80153709; // Invalid SKU number. (207)
        public const uint XONLINE_E_MUSICNET_INVALID_TRANSACTION_DATE                = 0x8015370A; // Transaction date is in the future. Request denied. (206)
        public const uint XONLINE_E_MUSICNET_ACCOUNT_CANCELED                        = 0x8015370B; // This account is canceled.  Requested operation not allowed. (205)
        public const uint XONLINE_E_MUSICNET_INVALID_RESUME_REQUEST                  = 0x8015370C; // Invalid resume request. This account is already active. (203)
        public const uint XONLINE_E_MUSICNET_CANNOT_CHANGE_OFFER                     = 0x8015370D; // Cannot change to an offer that is the same as the current offer. (202)
        public const uint XONLINE_E_MUSICNET_ACCOUNT_HAS_EXPIRED_TRIAL               = 0x8015370E; // This account has an expired trial. Cannot change the queued offer. (201)
        public const uint XONLINE_E_MUSICNET_ACCOUNT_ALREADY_HAS_TRIAL               = 0x8015370F; // Already have a trial. (228)
        public const uint XONLINE_E_MUSICNET_TRIAL_OFFER_EXPIRED                     = 0x80153710; // Trial offer has expired. (210)
        public const uint XONLINE_E_MUSICNET_MAXIMUM_PURCHASE_COMPONENTS_EXCEEDED    = 0x80153711; // Maximum number of purchase components per order exceeded. (229)
        public const uint XONLINE_E_MUSICNET_DUPLICATE_USER_NAME                     = 0x80153712; // Duplicate user name found (25)
        public const uint XONLINE_E_MUSICNET_INSUFFICIENT_FREE_TRACKS                = 0x80153713; // Insufficient free tracks remain to complete purchase (432)
        public const uint XONLINE_E_MUSICNET_ACCOUNT_ALREADY_HAS_QUEUED_OFFER        = 0x80153714; // Account already has a queued subscription offer (212)
        public const uint XONLINE_E_MUSICNET_INVALID_SUBSCRIPTION_FREE_PURCHASE       = 0x80153715; // Invalid subscription free purchase type(434)
        public const uint XONLINE_E_MUSICNET_CONTENT_RIGHT_UNAVAILABLE                = 0x80153716; // Content right not available for requested component(312)
        public const uint XONLINE_E_MUSICNET_END_ERROR_RANGE                         = 0x801537FF; // marks end of musicnet-related error codes

        // WMIS-specific XBOS HRESULTS                                               = 0x801538XX

        public const uint XONLINE_E_WMIS_UNKNOWN_ERROR                               = 0x80153800; // Generic WMIS error.  See server event log for specific details about what went wrong.
        public const uint XONLINE_E_WMIS_PURCHASE_DETAILS_NULL                       = 0x80153801; // WMIS is returning null on a GetVideoPurchaseDetails call.
        public const uint XONLINE_E_WMIS_UNKNOWN_ERROR_CONSOLE                       = 0x80153802; // Generic WMIS error on the console side.  The server should never return this error.
        public const uint DEPRECATED_XONLINE_E_WMIS_EMPTY_TITLE_TEXT                 = 0x80153803; // WMIS GetVideoPurchaseDetails returned an invalid empty title text field.

        // SyncCast-specific XBOS HRESULTS                                           = 0x801539XX
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_UNKNOWN_ERROR                = 0x80153900; // Generic SyncCast error.  See server event log for specific details about what went wrong.
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_LICENSE_TOO_LARGE            = 0x80153901; // SyncCast has returned a license too large to return to the client.
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_LICENSE_EMPTY                = 0x80153902; // SyncCast has returned an empty license when an exception was expected
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_CLIENT_CERT_INVALID          = 0x80153903; // Client cert is missing or invalid
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_CLIENT_CERT_ACCESS_DENIED    = 0x80153904; // Client cert access denied on the web service or the offer
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_INVALID_OFFER_ACTION         = 0x80153905; // An invalid action was requested for the given offer
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_REACHED_COUNTER_LIMIT        = 0x80153906; // Attempted to fulfill a request beyond the counter limit
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_REACHED_EXPIRATION_DATE      = 0x80153907; // Attempted to fulfill a request beyond the expiration date
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_EMPTY_DEVICE_NAME            = 0x80153908; // An empty device name was provided

        public const uint DEPRECATED_XONLINE_E_SYNCCAST_PLAYER_APP_REVOKED           = 0x80153A00; // The player application has been revoked
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_PLAYER_APP_SECURITY_UPGRADE  = 0x80153A01; // A security upgrade id required for the player application
        public const uint DEPRECATED_XONLINE_E_SYNCCAST_DEVICE_REVOKED               = 0x80153A02; // The device has been revoked


        // DRM License specific HRESULTS
        public const uint DEPRECATED_XONLINE_E_NO_VALID_LICENSE                      = 0x80153B01; // No license was available to acquire.
        public const uint DEPRECATED_XONLINE_E_VOD_LICENSE_EXPIRED                   = 0x80153B02; // Could not issue license as the VOD license acquisition window has closed
        public const uint DEPRECATED_XONLINE_E_NO_SCOID                              = 0x80153B03; // Could not retrieve SyncCast OfferId from WMIS
        public const uint DEPRECATED_XONLINE_E_VOD_INVALID_MACHINE                   = 0x80153B04; // Invalid machine.  Can only issue licenses to the purchasing machine.
        public const uint DEPRECATED_XONLINE_E_VOD_LICENSE_DELIVERED                 = 0x80153B05; // License has already been delivered and acknowledged
        // Internal FinBus HRESULTS                                                  = 0x80153CXX
        //

        public const uint XONLINE_S_FINBUS_NO_RETRYABLE_TRANSACTIONS                 = 0x00153C00;  // there are no retryable FinBus transactions in the t_finbus_transactions table
        public const uint XONLINE_E_FINBUS_TRANSACTION_NOT_FOUND                     = 0x80153C01;  // the FinBus transation does not exist in the t_finbus_transactions table
        public const uint XONLINE_E_FINBUS_SQL_TRANSACTION_FAILED                    = 0x80153C02;  // a SQL transaction using the t_finbus_transactions_table failed
        public const uint XONLINE_E_FINBUS_REDEMPTION_TRANSACTION_FAILED             = 0x80153C03;  // there was an error updating the FinBus item's status to Pending from PrePending
        public const uint XONLINE_S_FINBUS_RETRY_INTERVAL_EXCEEDED                   = 0x00153C04;  // a FinBus transaction was moved more to failure state becuase the retry interval was exceeded
        public const uint XONLINE_E_FINBUS_HEALTH_CHECK_ERROR                        = 0x80153C05;  // Error calling the finbus health check
        public const uint XONLINE_E_FINBUS_FAST_FAIL_ERROR                           = 0x80153C06;  // Fast fail error when calling FinBus endpoint
        public const uint XONLINE_E_FINBUS_PUBLISH_MESSAGE_ERROR                     = 0x80153C07;  // non-specific (catch all) FinBus PublishMessage error
        public const uint XONLINE_E_FINBUS_IS_SERVICE_ALIVE_ERROR                    = 0x80153C08;  // non-specific (catch all) FinBus IsServiceAlive error

        // Tracked API HRESULTs                                                      = 0x80153DXX
        public const uint XONLINE_E_TRACKED_API_DUPLICATE_TRACKING_GUID              = 0x80153D00;  // duplicate tracking guid found
        public const uint XONLINE_E_TRACKED_API_DATABASE_ERROR                       = 0x80153D01;  // error recording tracked api to database

        //
        // xuacs HRESULTS                                                            = 0x801540XX
        //
        public const uint XONLINE_S_ACCOUNTS_NAME_TAKEN                              = 0x00000010;

        public const uint XONLINE_E_ACCOUNTS_NAME_TAKEN                              = 0x80154000;
        public const uint XONLINE_E_ACCOUNTS_INVALID_KINGDOM                         = 0x80154001;
        public const uint XONLINE_E_ACCOUNTS_INVALID_USER                            = 0x80154002;
        public const uint XONLINE_E_ACCOUNTS_BAD_CREDIT_CARD                         = 0x80154003;
        public const uint XONLINE_E_ACCOUNTS_BAD_BILLING_ADDRESS                     = 0x80154004;
        public const uint XONLINE_E_ACCOUNTS_ACCOUNT_BANNED                          = 0x80154005;
        public const uint XONLINE_E_ACCOUNTS_PERMISSION_DENIED                       = 0x80154006;
        public const uint XONLINE_E_ACCOUNTS_INVALID_VOUCHER                         = 0x80154007;
        public const uint XONLINE_E_ACCOUNTS_DATA_CHANGED                            = 0x80154008; // unexpected modifications made during request.  commit is aborted to avoid overwriting modifcations.
        public const uint XONLINE_E_ACCOUNTS_VOUCHER_ALREADY_USED                    = 0x80154009;
        public const uint XONLINE_E_ACCOUNTS_OPERATION_BLOCKED                       = 0x8015400A;
        public const uint XONLINE_E_ACCOUNTS_POSTAL_CODE_REQUIRED                    = 0x8015400B;
        public const uint XONLINE_E_ACCOUNTS_TRY_AGAIN_LATER                         = 0x8015400C;
        public const uint XONLINE_E_ACCOUNTS_NOT_A_RENEWAL_OFFER                     = 0x8015400D;
        public const uint XONLINE_E_ACCOUNTS_RENEWAL_IS_LOCKED                       = 0x8015400E;
        public const uint XONLINE_E_ACCOUNTS_VOUCHER_REQUIRED                        = 0x8015400F;
        public const uint XONLINE_E_ACCOUNTS_ALREADY_DEPROVISIONED                   = 0x80154010;
        public const uint XONLINE_E_ACCOUNTS_INVALID_PRIVILEGE                       = 0x80154011;
        public const uint XONLINE_E_ACCOUNTS_INVALID_SIGNED_PASSPORT_PUID            = 0x80154012;
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_ALREADY_LINKED                 = 0x80154013;
        public const uint XONLINE_E_ACCOUNTS_MIGRATE_NOT_XBOX1_USER                  = 0x80154014;
        public const uint XONLINE_E_ACCOUNTS_MIGRATE_BAD_SUBSCRIPTION                = 0x80154015;
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_NOT_LINKED                     = 0x80154016;
        public const uint XONLINE_E_ACCOUNTS_NOT_XENON_USER                          = 0x80154017;
        public const uint XONLINE_E_ACCOUNTS_CREDIT_CARD_REQUIRED                    = 0x80154018;
        public const uint XONLINE_E_ACCOUNTS_MIGRATE_NOT_XBOXCOM_USER                = 0x80154019;
        public const uint XONLINE_E_ACCOUNTS_NOT_A_VOUCHER_OFFER                     = 0x8015401A;
        public const uint XONLINE_E_ACCOUNTS_REACHED_TRIAL_OFFER_LIMIT               = 0x8015401B; // Can't use trial offer because the limit for this console has already been reached
        public const uint XONLINE_E_ACCOUNTS_XBOX1_MANAGEMENT_BLOCKED                = 0x8015401C; // A Xenon user is not allowed to access certain features (such as account management) from an xbox1 console
        public const uint XONLINE_E_ACCOUNTS_OFFLINE_XUID_ALREADY_USED               = 0x8015401D; // The provided offline xuid has already been used to create an account
        public const uint XONLINE_E_ACCOUNTS_BILLING_PROVIDER_TIMEOUT                = 0x8015401E; // The billing provider operation timed out
        public const uint XONLINE_E_ACCOUNTS_MIGRATION_OFFER_NOT_FOUND               = 0x8015401F; // The billing offer id for the Xbox1 migration offer was not found
        public const uint XONLINE_E_ACCOUNTS_UNDER_AGE                               = 0x80154020; // Request cannot be processed because user is under-age.
        public const uint XONLINE_E_ACCOUNTS_XBOX1_LOGON_BLOCKED                     = 0x80154021; // The user account is restricted from signing on with Xbox1 titles
        public const uint XONLINE_E_ACCOUNTS_VOUCHER_INVALID_FOR_TIER                = 0x80154022; // The voucher supplied is valid but not for the user's tier
        public const uint XONLINE_E_ACCOUNTS_SWITCH_PASSPORT_QUEUED                  = 0x80154023; // The SwitchUserPassport operation was interrupted due to SCS or DB error and will be retried
        public const uint XONLINE_E_ACCOUNTS_SERVICE_NOT_PROVISIONED                 = 0x80154024; // The user account is not provisioned for this service type
        public const uint XONLINE_E_ACCOUNTS_ACCOUNT_UNBAN_BLOCKED                   = 0x80154025; // The user account has been permantely banned and cannot be revoked by a CUST tool
        public const uint XONLINE_E_ACCOUNTS_SWITCH_PASSPORT_INELIGIBLE              = 0x80154026; // The user has switched passports less than 30 days ago
        public const uint XONLINE_E_ACCOUNTS_ADDITIONAL_DATA_REQUIRED                = 0x80154027; // The user has not provided address or phone information for XeSetAccountInfo
        public const uint XONLINE_E_ACCOUNTS_SWITCH_PASSPORT_SCS_PENDING             = 0x80154028; // The user has a pending SCS points purchase request
        public const uint XONLINE_E_ACCOUNTS_SWITCH_PASSPORT_NO_BIRTHDATE            = 0x80154029; // The user has no birthdate present in their Passport profile
        // NOTE - THE NUMBERS BELOW ARE OUT OF ORDER, BUT WE RELEASED IT SO IT STAYS
        public const uint XONLINE_E_ACCOUNTS_GRADUATE_USER_NO_PRIVILEGE              = 0x8015102A; // User does not have privilege to graduate
        public const uint XONLINE_E_ACCOUNTS_GRADUATE_USER_NOT_CHILD                 = 0x8015102B; // User does not have a child account
        public const uint XONLINE_E_ACCOUNTS_GRADUATE_USER_NOT_ADULT                 = 0x8015102C; // User is not an adult (in their country)
        public const uint XONLINE_E_ACCOUNTS_GRADUATE_USER_NO_PI                     = 0x8015102D; // Client didn't specify payment instrument when one was required
        public const uint XONLINE_E_ACCOUNTS_GRADUATE_USER_PI_MISMATCH               = 0x8015102E; // User supplied existing payment instrument but personal information does not match
        public const uint XONLINE_E_ACCOUNTS_GRADUATE_USER_ALREADY                   = 0x8015102F; // User supplied is already graduated
        public const uint XONLINE_E_ACCOUNTS_SWITCH_PASSPORT_ADULT_TO_CHILD          = 0x80154030; // The user has an adult account but is trying to switch to a juvenile Passport
        public const uint XONLINE_E_ACCOUNTS_GRADUATE_USER_QUEUED                    = 0x80151031; // Graduation of the user was queued
        public const uint XONLINE_E_ACCOUNTS_SWITCH_PASSPORT_NEW_PASSPORT_INELIGIBLE = 0x80151032; // Cannot switch ownership of the specified account
        // NOTE - THE NUMBERS ABOVE ARE OUT OF ORDER, BUT WE RELEASED IT SO IT STAYS
        public const uint XONLINE_E_ACCOUNTS_NO_AUTHENTICATION_DATA                  = 0x80154033; // no authentication data was provided
        public const uint XONLINE_E_ACCOUNTS_CLIENT_TYPE_CONFIG_ERROR                = 0x80154034; // npdb configuration of client types in t_multisettings is invalid
        public const uint XONLINE_E_ACCOUNTS_CLIENT_TYPE_MISSING                     = 0x80154035; // client type is missing,  was not provided
        public const uint XONLINE_E_ACCOUNTS_CLIENT_TYPE_INVALID                     = 0x80154036; // client type provided is invalid
        public const uint XONLINE_E_ACCOUNTS_COUNTRY_NOT_AUTHORIZED                  = 0x80154037; // service type / client type combination is not authorized for specified country
        public const uint XONLINE_E_ACCOUNTS_TAG_CHANGE_REQUIRED                     = 0x80154038; // account is required to change their gamertag
        public const uint XONLINE_E_ACCOUNTS_ACCOUNT_SUSPENDED                       = 0x80154039; // account is otherwise disabled, banned, suspended, etc. and requires management
        public const uint XONLINE_E_ACCOUNTS_TERMS_OF_SERVICE_NOT_ACCEPTED           = 0x8015403A; // account is otherwise disabled, banned, suspended, etc. and requires management
        public const uint XONLINE_E_ACCOUNTS_SET_NO_AGE_OUT_QUEUED                   = 0x8015403B; // set passport no age out flag operation has been queued
        public const uint XONLINE_E_BILLING_USERACCOUNT_USER_NOT_FOUND               = 0x8015403C; // User not found in GetANID call.
        public const uint XONLINE_E_BILLING_USERACCOUNT_INVALID_CLIENT               = 0x8015403D; // Invalid client in GetANID call.
        public const uint XONLINE_E_BILLING_USERACCOUNT_XUID_DOES_NOT_MATCH_USER     = 0x8015403E; // Xuid does not match user in GetANID call.
        public const uint XONLINE_E_ACCOUNTS_MIGRATION_ERROR                         = 0x8015403F; // unspecified error migrating an XBOX 1 offer
        public const uint XONLINE_E_ACCOUNTS_PUID_TO_ANID_ERROR                      = 0x80154040; // unspecified error converting puid to anid
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_LOAD_USER_ERROR                = 0x80154041; // Error loading user by pasport puid
        public const uint XONLINE_E_ACCOUNTS_SWITCH_PASSPORT_ERROR                   = 0x80154042; // unspecified error switching user passport
        public const uint XONLINE_E_ACCOUNTS_OFFLINE_XUID                            = 0x80154043; // offline xuid prevents operation
        public const uint XONLINE_E_ACCOUNTS_RECOVER_ACCOUNT_ERROR                   = 0x80154044; // unspecified error recovering account
        public const uint XONLINE_E_ACCOUNTS_RENEWAL_ERROR                           = 0x80154045; // unspecified subscription renewal error
        public const uint XONLINE_E_BILLING_USERACCOUNT_CONTACTLIST_GAMERTAGS_ERROR  = 0x80154046; // Failed to talk to ABCH.
        public const uint XONLINE_E_ACCOUNTS_PUID_TO_ANID_FAILED                     = 0x80154047; // Couldn't transform a puid to an anid.
        public const uint XONLINE_E_ACCOUNTS_UPDATE_XBOX_COM_ACTIVITY_ERROR          = 0x80154048; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_UPS_GET_PROFILE_ERROR                   = 0x80154059; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_UPS_UPDATE_PROFILE_ERROR                = 0x8015404A; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_SET_ACCOUNT_INFO_ERROR                  = 0x8015404B; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_ADD_PAYMENT_INSTRUMENT_ERROR            = 0x8015404C; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_GET_ENCRYPTED_PROXY_PARAMETERS_ERROR = 0x8015404D; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_GET_FRIEND_MEMBER_NAME_ERROR   = 0x8015404E; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_GET_PUID_FROM_MEMBER_NAME_ERROR = 0x8015404F; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_GET_SECRET_QUESTIONS_ERROR     = 0x80154050; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_LOGIN_ERROR                    = 0x80154051; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_TERMS_OF_SERVICE_ERROR                  = 0x80154052; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_ACCOUNT_STATUS_ERROR                = 0x80154053; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_ARGO_SIGN_IN_ERROR                      = 0x80154054; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_ARGO_AUTHENTICATE_ACCOUNT_ERROR         = 0x80154055; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_CHANGE_SUBSCRIPTION_PAYMENT_INSTRUMENT_ERROR = 0x80154056; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_CLEAR_SUBSCRIPTIONS_ERROR               = 0x80154057; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_CREATE_ACCOUNT_ERROR                    = 0x80154058; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_DISABLE_SUBSCRIPTION_ERROR              = 0x80154059; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_ENUMERATE_ELIGIBLE_ERROR                = 0x8015405A; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_ANID_ERROR                          = 0x8015405B; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_LINKED_GAMERTAG_ERROR               = 0x8015405C; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_NO_AGE_OUT_ERROR                    = 0x8015405D; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_PAYMNET_INFO_ERROR                  = 0x8015405E; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_PAYMENT_INSTRUMENTS_ERROR           = 0x8015405F; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_POSTAL_CODE_ERROR                   = 0x80154060; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_SUBSCRIPTION_STATUS_ERROR           = 0x80154061; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_USER_INFO_ERROR                     = 0x80154062; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GRADUATE_USER_ERROR                     = 0x80154063; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_LINK_ACCOUNT_ERROR                      = 0x80154064; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_MIGRATE_USER_ERROR                      = 0x80154065; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_GET_USER_DATA_ERROR            = 0x80154066; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_REMOVE_PAYMENT_INSTRUMENT_ERROR         = 0x80154067; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_RESERVE_NAME_ERROR                      = 0x80154068; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_RESTORE_ACCOUNT_ERROR                   = 0x80154069; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_SET_NO_AGE_OUT_ERROR                    = 0x80154070; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_TERMS_OF_USE_ERROR                      = 0x80154071; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_SET_PAYMENT_INFO_ERROR                  = 0x80154072; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_SET_ACCOUNT_STATUS_ERROR                = 0x80154073; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_SET_USER_PIN_ERROR                      = 0x80154074; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_SET_USER_SETTINGS_ERROR                 = 0x80154075; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_TROUBLESHOOT_ACCOUNT_ERROR              = 0x80154076; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_UPDATE_PARENTAL_CONTROLS_ERROR          = 0x80154077; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_UPDATE_PAYMENT_INSTRUMENT_ERROR         = 0x80154078; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_VERIFY_BILLING_INFO_ERROR               = 0x80154079; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_VERIFY_BILLING_PIN_ERROR                = 0x8015407A; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_VERIFY_PARENT_CREDIT_CARD_ERROR         = 0x8015407B; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_VERIFY_VOUCHER_ERROR                    = 0x8015407C; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_VERIFY_VOUCHER_GET_OFFER_ERROR          = 0x8015407D; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_WEB_GET_USER_SETTINGS_ERROR             = 0x8015407E; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_ACKNOWLEDGE_DOWNGRADE_ERROR             = 0x8015407F; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_ACCOUNT_INFO_ERROR                  = 0x80154080; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_ACCOUNT_INFO_FROM_PASSPORT_ERROR    = 0x80154081; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_POINTS_BALANCE_ERROR                = 0x80154082; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_USER_SUBSCRIPTION_DETAILS_ERROR     = 0x80154083; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_USER_TYPE_ERROR                     = 0x80154084; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_USER_WEB_INFO_ERROR                 = 0x80154085; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_CHANGE_PASSWORD_ERROR          = 0x80154086; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_CREATE_ERROR                   = 0x80154087; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_GET_BUDDY_GAMERTAG_ERROR       = 0x80154088; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_RESERVE_GAMERTAG_ERROR                  = 0x80154089; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_GET_MEMBER_NAME_ERROR          = 0x8015408A; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PAYPAL_UNSUPPORTED_COUNTRY              = 0x8015408B; // PayPal not supported in user's country
        public const uint XONLINE_E_ACCOUNTS_CANNOT_REPLACE_VALID_PASSPORT           = 0x8015408D;
        public const uint XONLINE_E_ACCOUNTS_REPLACE_OWNER_PASSPORT_ERROR            = 0x8015408E; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_REPLACE_USER_PASSPORT_ERROR             = 0x8015408F; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_REPLACE_PASSPORT_QUEUED                 = 0x80154090; // The XeReplaceUserPassport operation was interrupted due to SCS or DB error and will be retried
        public const uint XONLINE_E_ACCOUNTS_GET_USER_TENURE_ERROR                   = 0x80154091; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_USER_TENURE_DATABASE_ERROR          = 0x80154092;
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_DATE_OF_BIRTH_ERROR         = 0x80154093; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_SWITCH_OWNER_PASSPORT_ERROR             = 0x80154094; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_INVALID_OWNER_PASSPORT_ERROR            = 0x80154095;
        public const uint XONLINE_E_ACCOUNTS_GET_SUBSCRIPTION_INFO_ERROR             = 0x80154096; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_GET_BILLING_NOTIFICATIONS_ERROR         = 0x80154097; // no notifications found
        public const uint XONLINE_E_ACCOUNTS_USER_GET_ACCOUNT_INFO_ERROR             = 0x80154098; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_USER_OPTED_OUT                          = 0x80154099;
        public const uint XONLINE_E_ACCOUNTS_GET_USER_TENURE_NO_POLICY               = 0x8015409A; // a configuration error
        public const uint XONLINE_E_ACCOUNTS_GET_USER_TENURE_NO_TENURE               = 0x8015409B;
        public const uint XONLINE_E_ACCOUNTS_GET_USER_TENURE_NO_LEVELS               = 0x8015409C; // a configuration error
        public const uint XONLINE_E_ACCOUNTS_GET_USER_TENURE_NO_MILESTONES           = 0x8015409D; // a configuration error
        public const uint XONLINE_I_ACCOUNTS_GET_USER_TENURE_NO_NEXT_MILESTONE       = 0x0015409E; // a configuration error
        public const uint XONLINE_E_ACCOUNTS_GET_SUBSCRIPTION_INFO_SILVER_USER       = 0x8015409F; // User is a silver account...
        public const uint XONLINE_E_ACCOUNTS_CANNOT_UNGRADUATE_USER                  = 0x801540A0; // cannot change a user's birthday from adult to child
        public const uint XONLINE_E_ACCOUNTS_INVALID_AGE                             = 0x801540A1; // cannot change a user's birthday to a date in the future, or long ago
        public const uint XONLINE_E_ACCOUNTS_MAX_ACCOUNTS_REACHED                    = 0x801540A2; // Max number of xbox accounts created from a machine has been reached
        public const uint XONLINE_E_ACCOUNTS_GENERATE_GAMERTAG_ERROR                 = 0x801540A3; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_USER_FREE_GAMERTAG_CHANGE_NOT_ELIGIBLE_ERROR = 0x801540A4; // User is not eligible for Free gamertag change
        public const uint XONLINE_E_ACCOUNTS_GET_CONSOLE_TRUST_LEVEL                 = 0x801540A5; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_SET_CONSOLE_TRUST_LEVEL                 = 0x801540A6; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_INVALID_CONSOLE_TRUST_LEVEL             = 0x801540A7; // Console Trust Level outside valid range
        public const uint XONLINE_E_ACCOUNTS_CREATE_MOBILE_ACCOUNT_ERROR             = 0x801540A8; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_ENUM_FAMILY_MEMBERS_ERROR               = 0x801540A9; // Error occurred during call to EnumFamilyMembers API
        public const uint XONLINE_E_ACCOUNTS_ADD_DEPENDENT_ERROR                     = 0x801540AA; // Error occurred during call to AddDependent API
        public const uint XONLINE_E_ACCOUNTS_INVALID_FAMILY_SUBSCRIPTION             = 0x801540AB; // No corresponding family subscription offer found in catalog.
        public const uint XONLINE_E_ACCOUNTS_INVALID_DEPENDENT_BASE                  = 0x801540AC; // Dependent does not have base subscription
        public const uint XONLINE_E_ACCOUNTS_INVALID_DEPENDENT_TIER                  = 0x801540AD; // Dependent is not silver
        public const uint XONLINE_E_ACCOUNTS_UNKNOWN_ERROR_CHANGE_STATE              = 0x801540AE; // Unknow error changing the state
        public const uint XONLINE_E_ACCOUNTS_UNKNOWN_ERROR_MOVE_DEP_SUBSCRIPTION     = 0x801540AF; // Unknow error moving dependent subscription
        public const uint XONLINE_E_ACCOUNTS_INVALID_COUNTRYID                       = 0x801540B0; // CountryDictionary.CountryCode returns null
        public const uint XONLINE_E_ACCOUNTS_INVALID_GAMERTAG                        = 0x801540B1; // VerifyGamerTag rejected gamertag
        public const uint XONLINE_E_ACCOUNTS_BIRTHDATE_INVALID                       = 0x801540B2; // Birthdate Invalid (future)
        public const uint XONLINE_E_ACCOUNTS_FORBIDDEN_GAMERTAG                      = 0x801540B3; // VetName failed for gamertag
        public const uint XONLINE_E_ACCOUNTS_FAMILY_GOLD_ASSIGNMENT_INELIGIBLE_ERROR = 0x801540B4; // User is not elegible to be granted dependent gold right in family subscription
        public const uint XONLINE_E_ACCOUNTS_GET_PARENTAL_CONTROLS_ERROR             = 0x801540B5; // Error in parental controls
        public const uint XONLINE_E_ACCOUNTS_GET_DEPENDENT_SIGNED_PUID_ERROR         = 0x801540B6; // Error in GetDependentSignedPuid
        public const uint XONLINE_E_ACCOUNTS_GET_BASE_SUBSCRIPTION_ERROR             = 0x801540B7; // No Base subscription for the user
        public const uint XONLINE_E_ACCOUNTS_MULTIPLE_ACTIVE_BASE_SUBSCRIPTION       = 0x801540B8; // Multiple Active base subscription
        public const uint XONLINE_E_ACCOUNTS_NO_ACTIVE_BASE_SUBSCRIPTION             = 0x801540B9; // No Active base subscription
        public const uint XONLINE_E_ACCOUNTS_INVALID_FAMILYGOLD_CONVERTION_VALUE     = 0x801540BA; // Invalid value configured for Family gold convertion value
        public const uint XONLINE_E_ACCOUNTS_FAMILY_GOLD_NOT_DEPENDENT_ERROR         = 0x801540BB; // User is not a dependent and can't be granted a gold seat in a family subscription
        public const uint XONLINE_E_ACCOUNTS_FAMILY_GOLD_NO_SEATS_REMAIN_ERROR       = 0x801540BC; // A dependent can't be assigned a gold seat in a family subscription because no seats remain.
        public const uint XONLINE_E_ACCOUNTS_FAMILY_GOLD_ALREADY_ASSIGNED_ERROR      = 0x801540BD; // A dependent can't be assigned a gold seat because they already occupy one
        public const uint XONLINE_E_ACCOUNTS_FAMILY_GOLD_BILLING_REGION_ERROR        = 0x801540BE; // A dependent can't be assigned a gold seat because their billing region does not match the owner's
        public const uint XONLINE_E_ACCOUNTS_FAMILY_GOLD_COOLDOWN_ERROR              = 0x801540BF; // A dependent can't be assigned a gold seat because the cooldown period has no expired
        public const uint XONLINE_E_ACCOUNTS_FAMILY_GOLD_TOO_MANY_USERS_ERROR        = 0x801540C0; // A dependent can't be assigned a gold seat because too many dependents have been assigned to gold seats recently
        public const uint XONLINE_E_ACCOUNTS_FAMILY_GOLD_UNTRUSTED_CONSOLE_ERROR     = 0x801540C1; // A dependent can't be assigned a gold seat because the console is not trusted
        public const uint XONLINE_E_ACCOUNTS_INVALID_MACHINEPUID                     = 0x801540C2; // Can't find the specified machine
        public const uint XONLINE_E_ACCOUNTS_INVALID_BETA_GROUPID                    = 0x801540C3; // Can't find the specified beta group
        public const uint XONLINE_E_ACCOUNTS_POINTS_TRANSFER_ERROR                   = 0x801540C4; // Unkown error transfering points balance
        public const uint XONLINE_E_ACCOUNTS_INVALID_DEPENDENT_PRIMARY               = 0x801540C5; // There is no parent child relationship between users
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_ERROR               = 0x801540C7; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_INELIGIBLE          = 0x801540C8; // The user has switched countries less than one year ago
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_INVALID_COUNTRY     = 0x801540C9; // The country requested is not a LIVE-enabled country
        public const uint XONLINE_E_ACCOUNTS_FAMILY_GOLD_DEPENDENT_HAS_FAMILY        = 0x801540CA; // A dependent can't be added because they have a family membership.
        public const uint XONLINE_E_ACCOUNTS_GET_PARENTAL_CONTROL_GROUP_TEMPLATES_ERROR = 0x801540CB; // Error in GetParentalControlGroupTemplates
        public const uint XONLINE_E_ACCOUNTS_GET_USER_PARENTAL_CONTROL_GROUP_ERROR   = 0x801540CC; // Error in GetUserParentalControlGroup
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_INVALID_LOCALE      = 0x801540CD; // The locale requested is not a valid LIVE locale
        public const uint XONLINE_S_ACCOUNTS_SWITCH_USER_COUNTRY_SAME_COUNTRY        = 0x001540CE; // The user requested a switch to the country already associated with their account
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_TRY_AGAIN           = 0x801540CF; // The operation was interrupted or timed out. Retry the call to determine the result.
        public const uint XONLINE_E_ACCOUNTS_UPDATE_PARENTAL_CONTROL_GROUP_ERROR     = 0x801540D0; // Error in UpdateParentalControlGroup
        public const uint XONLINE_E_ACCOUNTS_NEGATIVE_POINTS_VALUE                   = 0x801540D1; // Negative points value passed
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_ADULT_TO_CHILD      = 0x801540D2; // The user switching is an adult but would be a child in the new country.
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_DATABASE_ERROR      = 0x801540D3; // Database error as part of executing SwitchUserCountry
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_NO_MIGRATION_OFFER  = 0x801540D4; // No migration offer found for SwitchUserCountry
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_SUSPENDED_SUBSCRIPTION = 0x801540D5; // SwitchUserCountry does not allow migration for users with Xbox subscription which is suspended or expired
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_NON_XBOX_SUBSCRIPTION = 0x801540D6; // SwitchUserCountry does not allow migration for users with non-Xbox subscriptions such as Zune Pass, XNA Creators' Club, etc.
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_CHILD_ACCOUNT       = 0x801540D7; // SwitchUserCountry does not allow child accounts to migrate
        public const uint XONLINE_E_ACCOUNTS_SWITCH_USER_COUNTRY_FAMILY_ACCOUNT      = 0x801540D8; // SwitchUserCountry does not allow family accounts to migrate
        public const uint XONLINE_E_ACCOUNTS_GET_DEPENDENT_POINTS_BALANCE_ERROR      = 0x801540D9; // Unkown error getting dependent point balance
        public const uint XONLINE_E_ACCOUNTS_DEPENDENT_MOVE_SUBSCRIPTION             = 0x801540DA; // Error when moving dependents subscription
        public const uint XONLINE_E_ACCOUNTS_CREDENTIAL_LIST_BY_NAME_ERROR           = 0x801540DB; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_USER_GET_AGE_ERROR                      = 0x801540DC; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_USER_GET_AGE_GROUP_ERROR                = 0x801540DD; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_DEPENDENT_USER_IS_OWNER                 = 0x801540DE; // Error while creating owner a dependent user
        public const uint XONLINE_E_ACCOUNTS_OWNER_IS_DEPENDENT                      = 0x801540DF; // Error while creating dependent user as owner
        public const uint XONLINE_E_CREATE_BULK_USER_ERROR                           = 0x801540E0; // non-specific (catch all) api error
        public const uint XONLINE_E_USER_REWARDS_ELIGIBILITY_ERROR                   = 0x801540E1; // non-specific (catch all) api error
        public const uint XONLINE_E_SET_FAMILY_GOLD_SEAT_EXEMPTION_ERROR             = 0x801540E2; // non-specific (catch all) api error
        public const uint XONLINE_E_SET_FREE_GAMERTAG_ELIGIBLE_ERROR                 = 0x801540E3; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PREVIEW_SWITCH_USER_COUNTRY_ERROR       = 0x801540E4; // non-specific (catch all) api error
        public const uint XONLINE_S_ACCOUNTS_SWITCH_USER_COUNTRY_NO_MIGRATION_PATH   = 0x001540E5; // no country migration allowed from the current subscription offer
        public const uint XONLINE_S_ACCOUNTS_SWITCH_USER_COUNTRY_NO_MIGRATION_OFFER  = 0x001540E6; // no country  migration offer found for the subscription offer
        public const uint XONLINE_E_ACCOUNTS_SWITCH_OWNER_PASSPORT_USER_INELIGIBLE   = 0x801540E7; // user attempting to switch owner passport puids does not meet certain requirements
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_ADD_PROOF_ERROR                = 0x801540E8; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_GET_PROOFS_ERROR               = 0x801540E9; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_PASSPORT_GET_PROOF_TYPES_ERROR          = 0x801540EA; // non-specific (catch all) api error
        public const uint XONLINE_E_ACCOUNTS_HCP_SERVICE_CALL_ERROR                  = 0x801540EB; // HCP service call failed

        // MSN RR-specific XBOS HRESULTS                                             = 0x801541XX
        public const uint XONLINE_E_MSNRR_BEGIN_ERROR_RANGE                          = 0x80154100; // marks beginning of msnrr-related error codes

        public const uint XONLINE_E_MSNRR_UNKNOWN_ERROR                              = 0x80154100; // Generic MSNRR error.  See server event log for specific details about what went wrong.
        public const uint XONLINE_E_MSNRR_INVALID_CONTENT_TYPE_ID                    = 0x80154101; // Invalid content type id. This error also occurs if content type does not have a rating attribute or review field.
        public const uint XONLINE_E_MSNRR_INVALID_ITEM_ID                            = 0x80154102; // Invalid item id
        public const uint XONLINE_E_MSNRR_PUID_CANNOT_BE_ZERO                        = 0x80154103; // PUID cannot be zero
        public const uint XONLINE_E_MSNRR_USE_MULTIPLE_RATING                        = 0x80154104; // Content type has multiple rating attribute ids, use the Multiple Rating Interface.
        public const uint XONLINE_E_MSNRR_INVALID_TRANSACTION_TOKEN                  = 0x80154105; // Token does not match request parameters, start over with no token.


        // Token related HRESULTS                                                    = 0x801542XX
        public const uint XONLINE_E_TOKEN_UNKNOWN_ERROR                              = 0x80154200; // Generic token error.  See server event log for specific details about what went wrong.
        public const uint XONLINE_E_TOKEN_FILE_NOT_FOUND                             = 0x80154201; // Token File Not Found
        public const uint XONLINE_E_TOKEN_REQUESTED_TOKENS_EXCEEDS_MAXIMUM_ALLOWABLE = 0x80154202;
        public const uint XONLINE_E_TOKEN_INVALID_START_PARAMETER                    = 0x80154203;
        public const uint XONLINE_E_TOKEN_MALFORMED_TOKEN_ENTRY_FOUND                = 0x80154204;
        public const uint XONLINE_E_TOKEN_MALFORMED_5X5_TOKEN_CODE_FOUND             = 0x80154205;
        public const uint XONLINE_E_TOKEN_FILE_COULD_NOT_BE_DECRYPTED                = 0x80154206;
        public const uint XONLINE_E_TOKEN_EOF_REACHED_BEFORE_ALL_TOKENS_RETRIEVED    = 0x80154207;
        public const uint XONLINE_E_TOKEN_JOB_NOT_IN_REQUIRED_STATE                  = 0x80154208;
        public const uint XONLINE_E_TOKEN_NOT_YET_REDEEMABLE                         = 0x80154209; // token cannot be redeemed yet because the token category is not flagged as redeemable
        public const uint XONLINE_E_TOKEN_LOAD_SCS_ERROR                             = 0x80154210;

        // Token category related HRESULTS                                           = 0x8015421X;
        public const uint XONLINE_E_TOKEN_DUPLICATE_CATEGORY_NAME                    = 0x80154211; // A duplicate token category name is found when trying to create a new token category.
        public const uint XONLINE_E_TOKEN_NO_CATEGORY_FOUND                          = 0x80154212; // Cannot find the token category.
        public const uint XONLINE_E_TOKEN_CATEGORY_READ_ONLY_PROPERTY_CHANGE         = 0x80154213; // The "read only" properties of token category cannot be changed.
        // Token Job related HRESULTS
        public const uint XONLINE_E_TOKEN_JOB_DATABASE_ERROR                         = 0x80154220; // Unexpected database error manipulating Token Job in NPDB
        public const uint XONLINE_E_TOKEN_JOB_NOT_FOUND                              = 0x80154221; // Token Job either not present or not currently in Pending or abandoned state
    // Token sequence number HRESULTS
        public const uint XONLINE_E_TOKEN_SEQUENCE_NUMBER_INVALID_INDEX              = 0x80154231; // We can't generate sequence number because the index is too large.
        public const uint XONLINE_E_TOKEN_EXPIRED_TOKEN_CATEGORY                     = 0x80154232; // Tokens cannot be generated for an expired token category

        //
        // Notification HRESULTS                                                     = 0x801550XX
        //
        public const uint XONLINE_E_NOTIFICATION_BAD_CONTENT_TYPE                    = 0x80155000;
        public const uint XONLINE_E_NOTIFICATION_REQUEST_TOO_SMALL                   = 0x80155001;
        public const uint XONLINE_E_NOTIFICATION_INVALID_MESSAGE_TYPE                = 0x80155002;
        public const uint XONLINE_E_NOTIFICATION_NO_ADDRESS                          = 0x80155003;
        public const uint XONLINE_E_NOTIFICATION_INVALID_PUID                        = 0x80155004;
        public const uint XONLINE_E_NOTIFICATION_NO_CONNECTION                       = 0x80155005;
        public const uint XONLINE_E_NOTIFICATION_SEND_FAILED                         = 0x80155006;
        public const uint XONLINE_E_NOTIFICATION_RECV_FAILED                         = 0x80155007;
        public const uint XONLINE_E_NOTIFICATION_MESSAGE_TRUNCATED                   = 0x80155008;

        //
        // Match Service HRESULTS                                                    = 0x801551XX
        //
        public const uint XONLINE_E_MATCH_INVALID_SESSION_ID                         = 0x80155100;  // specified session id does not exist
        public const uint XONLINE_E_MATCH_INVALID_TITLE_ID                           = 0x80155101;  // specified title id is zero, or does not exist
        public const uint XONLINE_E_MATCH_INVALID_DATA_TYPE                          = 0x80155102;  // attribute ID or parameter type specifies an invalid data type
        public const uint XONLINE_E_MATCH_REQUEST_TOO_SMALL                          = 0x80155103;  // the request did not meet the minimum length for a valid request
        public const uint XONLINE_E_MATCH_REQUEST_TRUNCATED                          = 0x80155104;  // the self described length is greater than the actual buffer size
        public const uint XONLINE_E_MATCH_INVALID_SEARCH_REQ                         = 0x80155105;  // the search request was invalid
        public const uint XONLINE_E_MATCH_INVALID_OFFSET                             = 0x80155106;  // one of the attribute/parameter offsets in the request was invalid.  Will be followed by the zero based offset number.
        public const uint XONLINE_E_MATCH_INVALID_ATTR_TYPE                          = 0x80155107;  // the attribute type was something other than user or session
        public const uint XONLINE_E_MATCH_INVALID_VERSION                            = 0x80155108;  // bad protocol version in request
        public const uint XONLINE_E_MATCH_OVERFLOW                                   = 0x80155109;  // an attribute or parameter flowed past the end of the request
        public const uint XONLINE_E_MATCH_INVALID_RESULT_COL                         = 0x8015510A;  // referenced stored procedure returned a column with an unsupported data type
        public const uint XONLINE_E_MATCH_INVALID_STRING                             = 0x8015510B;  // string with length-prefix of zero, or string with no terminating null
        public const uint XONLINE_E_MATCH_STRING_TOO_LONG                            = 0x8015510C;  // string exceeded 400 characters
        public const uint XONLINE_E_MATCH_BLOB_TOO_LONG                              = 0x8015510D;  // blob exceeded 800 bytes
        public const uint XONLINE_E_MATCH_INVALID_ATTRIBUTE_ID                       = 0x80155110;  // attribute id is invalid
        public const uint XONLINE_E_MATCH_SESSION_ALREADY_EXISTS                     = 0x80155112;  // session id already exists in the db
        public const uint XONLINE_E_MATCH_CRITICAL_DB_ERR                            = 0x80155115;  // critical error in db
        public const uint XONLINE_E_MATCH_NOT_ENOUGH_COLUMNS                         = 0x80155116;  // search result set had too few columns
        public const uint XONLINE_E_MATCH_PERMISSION_DENIED                          = 0x80155117;  // incorrect permissions set on search sp
        public const uint XONLINE_E_MATCH_INVALID_PART_SCHEME                        = 0x80155118;  // title specified an invalid partitioning scheme
        public const uint XONLINE_E_MATCH_INVALID_PARAM                              = 0x80155119;  // bad parameter passed to sp
        public const uint XONLINE_E_MATCH_DATA_TYPE_MISMATCH                         = 0x8015511D;  // data type specified in attr id did not match type of attr being set
        public const uint XONLINE_E_MATCH_SERVER_ERROR                               = 0x8015511E;  // error on server not correctable by client
        public const uint XONLINE_E_MATCH_NO_USERS                                   = 0x8015511F;  // no authenticated users in search request.
        public const uint XONLINE_E_MATCH_INVALID_BLOB                               = 0x80155120;  // invalid blob attribute
        public const uint XONLINE_E_MATCH_TOO_MANY_USERS                             = 0x80155121;  // too many users in search request
        public const uint XONLINE_E_MATCH_INVALID_FLAGS                              = 0x80155122;  // invalid flags were specified in a search request
        public const uint XONLINE_E_MATCH_PARAM_MISSING                              = 0x80155123;  // required parameter not passed to sp
        public const uint XONLINE_E_MATCH_TOO_MANY_PARAM                             = 0x80155124;  // too many paramters passed to sp or in request structure
        public const uint XONLINE_E_MATCH_DUPLICATE_PARAM                            = 0x80155125;  // a paramter was passed to twice to a search procedure
        public const uint XONLINE_E_MATCH_TOO_MANY_ATTR                              = 0x80155126;  // too many attributes in the request structure
        public const uint XONLINE_E_MATCH_CONCURRENT_REQ_CONFLICT                    = 0x80155127;  // this request conflicted with another that was in progress
        public const uint XONLINE_E_MATCH_SESSION_TYPE_MISMATCH                      = 0x80155128;  // this request was operation of a row type (breadcrumb vs. sandwich) which mismatched.
        public const uint XONLINE_E_MATCH_LOCK_ALREADY_RELEASED                      = 0x80155129;  // the session was expected to be locked, but it was actually unlocked..

        //
        // Session API HRESULTS                                                      = 0x801552XX
        //
        public const uint XONLINE_E_SESSION_NOT_FOUND                                = 0x80155200;   // the specified session was not found
        public const uint XONLINE_E_SESSION_INSUFFICIENT_PRIVILEGES                  = 0x80155201;   // the requester does not have permissions to perform this operation

        //
        // Audit API HRESULTS                                                        = 0x80155300 - 0x8015537F
        // These don't ever go on the wire.
        //
        public const uint XONLINE_E_AUDIT_INVALID_SUBSYSTEM                          = 0x80155300;   // use specified unknown subsystem
        public const uint XONLINE_E_AUDIT_NO_SETTING                                 = 0x80155301;   // npdb setting for subsystem does not defined
        public const uint XONLINE_E_AUDIT_LOG_FAILURE                                = 0x80155302;   // error writing to audit log (database)

        //
        // Fse API HRESULTS                                                          = 0x80155380 - 0x801553FF
        //
        public const uint XONLINE_E_FSE_ERROR                                        = 0x80155380;   // generic unhandled fse exception
        public const uint XONLINE_E_FSE_BOOKMARK_INVALID_SETTING                     = 0x80155381;   // invalid bookmark setting (range)
        public const uint XONLINE_E_FSE_BOOKMARK_NO_SETTING                          = 0x80155382;   // missing bookmark setting

        public const uint XONLINE_E_FSE_HANDLER_MISSING                              = 0x80155388;   // application page or result handler is missing
        public const uint XONLINE_E_FSE_HANDLER_CREATE_ERROR                         = 0x80155389;   // unhandled application exception derializing result
        public const uint XONLINE_E_FSE_HANDLER_MERGE_ERROR                          = 0x8015538A;   // unhandled application exception merge pages
        public const uint XONLINE_E_FSE_HANDLER_EXTRACT_ERROR                        = 0x8015538B;   // unhandled application exception extracting from page
        public const uint XONLINE_E_FSE_HANDLER_SPLIT_ERROR                          = 0x8015538C;   // unhandled application exception splitting page

        public const uint XONLINE_E_FSE_CACHE_INVALID_EXPIRATION                     = 0x80155390;   // invalid cache expriation time
        public const uint XONLINE_E_FSE_CACHE_KEY_TOO_LONG                           = 0x80155391;   // cache key is longer than xbanc configuration setting
        public const uint XONLINE_S_FSE_CACHE_ENTRY_FOUND                            = 0x00155392;   // cache entry found successfully
        public const uint XONLINE_E_FSE_CACHE_TIMEOUT                                = 0x80155393;   // timeout waiting for cache entry
        public const uint XONLINE_E_FSE_CACHE_ERROR                                  = 0x80155394;   // exception thrown out of xbanc proxy
        public const uint XONLINE_E_FSE_CACHE_QUERY_ERROR                            = 0x80155395;   // exception thrown out of xbanc proxy
        public const uint XONLINE_E_FSE_CACHE_INSERT_ERROR                           = 0x80155396;   // exception thrown out of xbanc proxy

        public const uint XONLINE_E_FSE_CONFIG_METHOD_NOT_FOUND                      = 0x801553A0;   // configured method was not found
        public const uint XONLINE_E_FSE_CONFIG_NO_INTERFACE                          = 0x801553A1;   // no interface for configured method
        public const uint XONLINE_E_FSE_CONFIG_PARAM_ERROR                           = 0x801553A2;   // parameter configuration is invalid (couldn't be parsed)
        public const uint XONLINE_E_FSE_CONFIG_UNKNOWN_TYPE                          = 0x801553A3;   // unknown parameter type (won't be able to convert)
        public const uint XONLINE_E_FSE_CONFIG_MIN_OCCURS_INVALID                    = 0x801553A4;   // minOccurs < 0
        public const uint XONLINE_E_FSE_CONFIG_MAX_OCCURS_INVALID                    = 0x801553A5;   // maxOccurs < 1
        public const uint XONLINE_E_FSE_CONFIG_OCCURENCE_INVERSION                   = 0x801553A6;   // minOccurs > maxOccurs
        public const uint XONLINE_E_FSE_CONFIG_DUPLICATE_DELEGATE                    = 0x801553A7;   // parameter delegate already exists
        public const uint XONLINE_E_FSE_CONFIG_PAGE_SIZE_INVALID                     = 0x801553A8;   // cache page size or db page size are invalid

        public const uint XONLINE_E_FSE_DATABASE_ERROR                               = 0x801553B0;   // generic database error
        public const uint XONLINE_E_FSE_DATABASE_CONNECT_ERROR                       = 0x801553B1;   // generic database connection error
        public const uint XONLINE_E_FSE_DATABASE_EXECUTE_ERROR                       = 0x801553B2;   // generic database execute error

        public const uint XONLINE_E_FSE_METHOD_ERROR                                 = 0x801553C0;   // generic method error
        public const uint XONLINE_E_FSE_METHOD_NOT_FOUND                             = 0x801553C1;   // method called by user does not exist
        public const uint XONLINE_E_FSE_METHOD_RETRY_COUNT_EXCEEDED                  = 0x801553C2;   // retry count exceeded when calling database
        public const uint XONLINE_E_FSE_METHOD_RESULT_NOT_PAGED                      = 0x801553C3;   // error constructing paged result

        public const uint XONLINE_E_FSE_PARAM_LIST_INVALID                           = 0x801553D0;   // number of names and values do not match
        public const uint XONLINE_E_FSE_PARAM_MISSING                                = 0x801553D1;   // missing required (non-optional) parameter
        public const uint XONLINE_E_FSE_PARAM_UNEXPECTED                             = 0x801553D2;   // extra unrecognized / unexpected parameter
        public const uint XONLINE_E_FSE_PARAM_INTERNAL_ERROR                         = 0x801553D3;   // internal programming error
        public const uint XONLINE_E_FSE_PARAM_TOO_MANY                               = 0x801553D4;   // too many parameters
        public const uint XONLINE_E_FSE_PARAM_INVALID_VALUE                          = 0x801553D5;   // invalid param value (fails regex checks)
        public const uint XONLINE_E_FSE_PARAM_CONVERSION_ERROR                       = 0x801553D6;   // error converting value to configured type
        public const uint XONLINE_E_FSE_PARAM_DELEGATE_FAILURE                       = 0x801553D7;   // a parameter modifying delegate defined by the application threw an exception
        public const uint XONLINE_E_FSE_PARAM_IS_NULL                                = 0x801553D8;   // required parameter is null
        public const uint XONLINE_E_FSE_PARAM_TOO_FEW                                = 0x801553D9;   // number of values are is too few
        public const uint XONLINE_E_FSE_PARAM_INTERNAL                               = 0x801553DA;   // supplied parameter is internal only
        public const uint XONLINE_E_FSE_PARAM_RESERVED                               = 0x801553DB;   // supplied parameter name is reserved

        public const uint XONLINE_E_FSE_BIN_ERROR_EXECUTING                          = 0x801553E0;   // Error executing the FsePlugin
        public const uint XONLINE_E_FSE_BIN_ERROR_CONSTRUCTING                       = 0x801553E1;   // Error contructing the FsePlugin

        //
        // Catalog Stored Procedure HRESULTS                                         = 0x80155400 - 0x8015547F
        //
        public const uint XONLINE_E_CATALOG_INVALID_DETAIL_VIEW                      = 0x80155400;   // detail view value is invalid
        public const uint XONLINE_E_CATALOG_INVALID_OFFER_FILTER_LEVEL               = 0x80155401;   // offer filter level value is invalid
        public const uint XONLINE_E_CATALOG_INVALID_ORDER_BY                         = 0x80155402;   // order by value is invalid
        public const uint XONLINE_E_CATALOG_INVALID_ORDER_DIRECTION                  = 0x80155403;   // order direction value is invalid
        public const uint XONLINE_E_CATALOG_INVALID_RANKING_TYPE                     = 0x80155404;   // invalid ranking type in full text search
        public const uint XONLINE_E_CATALOG_INVALID_LOCALE                           = 0x80155405;   // invalid locale in full text search
        public const uint XONLINE_E_CATALOG_INVALID_VIDEO_FILTER                     = 0x80155406;   // invalid video filter in FindVideos
        public const uint XONLINE_E_CATALOG_INVALID_EDITORIAL_PRIV                   = 0x80155407;   // invalid editorial privilege

        public const uint XONLINE_E_CATALOG_INVALID_SETTING                          = 0x80155410;   // catalog service could not process a setting update
        public const uint XONLINE_E_CATALOG_ERROR                                    = 0x80155411;   // unspecified catalog error
        public const uint XONLINE_E_CATALOG_DESERIALIZATION_ERROR                    = 0x80155412;   // could not deserialize catalog result
        public const uint XONLINE_E_CATALOG_SUBSCRIPTIONS_INVALID_ARGS               = 0x80155413;   // Invalid Argument passed to FindSubscriptionProducts API

        // Service Tunnel HRESULTS                                                   = 0x80155480 - 0x801554FF

        public const uint XONLINE_E_SVCTUNNEL_ERROR                                  = 0x80155480; // unspecified svctunnel error
        public const uint XONLINE_E_SVCTUNNEL_TIMEOUT                                = 0x80155481; // svctunnel timeout error
        public const uint XONLINE_E_SVCTUNNEL_GET_USER_INFO_ERROR                    = 0x80155482; // unspecified svctunnel get user info error
        public const uint XONLINE_E_SVCTUNNEL_SEND_USER_FEEDBACK_ERROR               = 0x80155483; // unspecified svctunnel send feedback error
        public const uint XONLINE_E_SVCTUNNEL_GET_GAMERTAG_ERROR                     = 0x80155484; // unspecified svctunnel get gamertag error
        public const uint XONLINE_E_SVCTUNNEL_GET_USER_ID_ERROR                      = 0x80155485; // unspecified svctunnel get user id error
        public const uint XONLINE_E_SVCTUNNEL_GET_FRIENDS_ERROR                      = 0x80155486; // unspecified svctunnel get friends error
        public const uint XONLINE_E_SVCTUNNEL_GET_MESSAGES_ERROR                     = 0x80155487; // unspecified svctunnel get messages error
        public const uint XONLINE_E_SVCTUNNEL_FRIEND_REQUEST_ERROR                   = 0x80155488; // unspecified svctunnel friend request error
        public const uint XONLINE_E_SVCTUNNEL_GAME_INVITE_ERROR                      = 0x80155489; // unspecified svctunnel game invite error
        public const uint XONLINE_E_SVCTUNNEL_MUTE_USER_ERROR                        = 0x8015548A; // unspecified svctunnel mute user error
        public const uint XONLINE_E_SVCTUNNEL_SET_NOTIFICATION_ERROR                 = 0x8015548B; // unspecified svctunnel set notification error

        //
        // XCrypto HRESULTS                                                          = 0x801555XX
        //
        public const uint XONLINE_E_XCRYPTO_ERROR                                    = 0x80155500;   // Generic error
        public const uint XONLINE_E_XCRYPTO_CONFIG_ERROR                             = 0x80155501;   // NPDB configuration error.
        public const uint XONLINE_E_XCRYPTO_KEY_ERROR                                = 0x80155502;   // Error creating crypto key.
        public const uint XONLINE_E_XCRYPTO_CACHE_ERROR                              = 0x80155503;   // Error creating / refreshing a cache.  Most likely due to a key error.
        public const uint XONLINE_E_XCRYPTO_REQUEST_FAILED                           = 0x80155504;   // An xcrypto request has failed.
        public const uint XONLINE_E_XCRYPTO_NCIPHER_ERROR                            = 0x80155505;   // Error calling down into nCipher wrap, which goes down to the nCipher hardware device.

        //
        // Messaging Service HRESULTS                                                = 0x80155AXX
        //
        public const uint XONLINE_E_MESSAGE_INVALID_MESSAGE_ID                       = 0x80155A01;   // the specified message was not found
        public const uint XONLINE_E_MESSAGE_PROPERTY_DOWNLOAD_REQUIRED               = 0x80155A02;   // the property was too large to fit into the details block, it must be retrieved separately using XOnlineMessageDownloadAttachmentxxx
        public const uint XONLINE_E_MESSAGE_PROPERTY_NOT_FOUND                       = 0x80155A03;   // the specified property tag was not found
        public const uint XONLINE_E_MESSAGE_NO_VALID_SENDS_TO_REVOKE                 = 0x80155A04;   // no valid sends to revoke were found
        public const uint XONLINE_E_MESSAGE_NO_MESSAGE_DETAILS                       = 0x80155A05;   // the specified message does not have any details
        public const uint XONLINE_E_MESSAGE_INVALID_TITLE_ID                         = 0x80155A06;   // an invalid title ID was specified
        public const uint XONLINE_E_MESSAGE_SENDER_BLOCKED                           = 0x80155A07;   // a send failed because the recipient has blocked the sender
        public const uint XONLINE_E_MESSAGE_MAX_DETAILS_SIZE_EXCEEDED                = 0x80155A08;   // the property couldn't be added because the maximum details size would be exceeded
        public const uint XONLINE_E_MESSAGE_INVALID_MESSAGE_TYPE                     = 0x80155A09;
        public const uint XONLINE_E_MESSAGE_USER_OPTED_OUT                           = 0x80155A0A;
        public const uint XONLINE_E_MESSAGE_INSUFFICIENT_PRIVILEGES                  = 0x80155A0B;   // the sender does not have permissions to send this message
        public const uint XONLINE_E_MESSAGE_UNDELIVERABLE                            = 0x80155A0C;   // the recipient does not have permissions to receive this message
        public const uint XONLINE_E_MESSAGE_THROTTLED                                = 0x80155A0D;  // the sender has sent too many messages today.
        // Success codes returned by Messages                                        = 0x00155AXX
        public const uint XONLINE_S_MESSAGE_PENDING_SYNC                             = 0x00155A01;   // updated message list is currently being retrieved (after logon or disabling summary refresh), returned results may be out of date

        //
        // Errors returned by uodb procs                                             = 0x801560XX
        //
        public const uint XONLINE_E_UODB_KEY_ALREADY_EXISTS                          = 0x80156000;  // service key already exists when attempting to insert key
        public const uint XONLINE_E_UODB_INEXISTENT_TITLE_ID                         = 0x80156001;
        public const uint XONLINE_E_UODB_KEY_NOT_FOUND                               = 0x80156002;
        public const uint XONLINE_E_SERVICE_KEY_NOT_FOUND                            = 0x80156002;
        public const uint XONLINE_E_UODB_INEXISTENT_OFFER_ID                         = 0x80156003;
        public const uint XONLINE_E_SERVICE_KEY_IMPORT_ERROR                         = 0x80156004;
        public const uint XONLINE_E_UODB_INVALID_SUBSCRIPTION_PAYMENT_TYPE           = 0x80156005;
        public const uint XONLINE_E_UODB_DUPLICATE_SUBSCRIPTION_INFO                 = 0x80156006;

        //
        // Query service HRESULTS                                                    = 0x801561XX
        //
        public const uint XONLINE_E_QUERY_ERROR                                      = 0x80156100; // unspecified query error
        public const uint XONLINE_E_QUERY_QUOTA_FULL                                 = 0x80156101; // this user or team's quota for the dataset is full.  you must remove an entity first.
        public const uint XONLINE_E_QUERY_ENTITY_NOT_FOUND                           = 0x80156102; // the requested entity didn't exist in the provided dataset.
        public const uint XONLINE_E_QUERY_PERMISSION_DENIED                          = 0x80156103; // the user tried to update or delete an entity that he didn't own.
        public const uint XONLINE_E_QUERY_ATTRIBUTE_TOO_LONG                         = 0x80156104; // attribute passed exceeds schema definition
        public const uint XONLINE_E_QUERY_UNEXPECTED_ATTRIBUTE                       = 0x80156105; // attribute passed was a bad param for the database operation
        public const uint XONLINE_E_QUERY_RETHROW_ERROR                              = 0x80156106; // rethrow the original exception (used internally only)
        public const uint XONLINE_E_QUERY_INVALID_ACTION                             = 0x80156107; // the specified action (or dataset) doesn't have a select action associated with it.
        public const uint XONLINE_E_QUERY_SPEC_COUNT_MISMATCH                        = 0x80156108; // the provided number of QUERY_ATTRIBUTE_SPECs doesn't match the number returned by the procedure
        public const uint XONLINE_E_QUERY_DATASET_NOT_FOUND                          = 0x80156109; // The specified dataset id was not found.
        public const uint XONLINE_E_QUERY_PROCEDURE_NOT_FOUND                        = 0x8015610A; // The specified proc index was not found.
        public const uint XONLINE_E_QUERY_DUPLICATE_ENTRY                            = 0x8015610B; // An entry already exists that conflicts with the unique data index specified for this dataset
        public const uint XONLINE_E_QUERY_RETRY                                      = 0x8015610C; // Retry if possible

        //
        // Competitions plugin HRESULTS                                              = 0x801562XX
        //
        public const uint XONLINE_E_COMP_ERROR                                       = 0x80156200; // Unspecified comp error
        public const uint XONLINE_E_COMP_ACCESS_DENIED                               = 0x80156202; // The specified source (client) is not permitted to execute this method
        public const uint XONLINE_E_COMP_REGISTRATION_CLOSED                         = 0x80156203; // The competition is closed to registration
        public const uint XONLINE_E_COMP_FULL                                        = 0x80156204; // The competition has reached it's max enrollment
        public const uint XONLINE_E_COMP_NOT_REGISTERED                              = 0x80156205; // The user or team isn't registered for the competition
        public const uint XONLINE_E_COMP_CANCELLED                                   = 0x80156206; // The competition has been cancelled, and the operation is invalid.
        public const uint XONLINE_E_COMP_CHECKIN_TIME_INVALID                        = 0x80156207; // The user is attempting to checkin to an event outside the allowed time.
        public const uint XONLINE_E_COMP_CHECKIN_BAD_EVENT                           = 0x80156208; // The user is attempting to checkin to an event in which they are not a valid participant.
        public const uint XONLINE_E_COMP_CHECKIN_EVENT_SCORED                        = 0x80156209; // The user is attempting to checkin to an event which has already been scored by the service (user has forfeited or been ejected)
        public const uint XONLINE_S_COMP_CHECKIN_EVENT_SCORED                        = 0x00156209; // The user is attempting to checkin to an event but the users event has been updated. Re-query for a new event
        public const uint XONLINE_E_COMP_UNEXPECTED                                  = 0x80156210; // Results from the Database are unexpected or inconsistent with the current operation.
        public const uint XONLINE_E_COMP_TOPOLOGY_ERROR                              = 0x80156216; // The topology request cannot be fulfilled by the server
        public const uint XONLINE_E_COMP_TOPOLOGY_PENDING                            = 0x80156217; // The topology request has not completed yet
        public const uint XONLINE_E_COMP_CHECKIN_TOO_EARLY                           = 0x80156218; // The user is attempting to checkin to an event outside the allowed time.
        public const uint XONLINE_E_COMP_ALREADY_REGISTERED                          = 0x80156219; // The user has already registered for this competition
        public const uint XONLINE_E_COMP_INVALID_ENTRANT_TYPE                        = 0x8015621A; // A team was specified for a non-team competition, or a user was specified for a team competition
        public const uint XONLINE_E_COMP_TOO_LATE                                    = 0x8015621B; // The time alloted for performing the requested action has already passed.
        public const uint XONLINE_E_COMP_TOO_EARLY                                   = 0x8015621C; // The specified action cannot yet be peformed.
        public const uint XONLINE_E_COMP_NO_BYES_AVAILABLE                           = 0x8015621D; // No byes remain to be granted
        public const uint XONLINE_E_COMP_SERVICE_OUTAGE                              = 0x8015621E; // A service outage has occured, try again in a bit
        public const uint XONLINE_S_COMP_SERVICE_OUTAGE                              = 0x0000000F; // A service outage was detected, evevnts were successfully rescheduled.  (used by cron/logging only)

        //
        // v1 Message Service HRESULTS                                               = 0x801570XX
        //
        public const uint XONLINE_E_MSGSVR_INVALID_REQUEST                           = 0x80157001; // request type was not one of the expected values

        //
        // String Service HRESULTS                                                   = 0x801571XX
        //
        public const uint XONLINE_E_STRING_ERROR                                     = 0x80157100;  // unspecified error
        public const uint XONLINE_E_STRING_TOO_LONG                                  = 0x80157101; // the string was longer than the allowed maximum
        public const uint XONLINE_E_STRING_OFFENSIVE_TEXT                            = 0x80157102; // the string contains offensive text
        public const uint XONLINE_E_STRING_NO_DEFAULT_STRING                         = 0x80157103; // returned by AddString when no string of the language specified as the default is found
        public const uint XONLINE_E_STRING_INVALID_LANGUAGE                          = 0x80157104; // returned by AddString when an invalid language is specified for a string
        public const uint XONLINE_E_STRING_LANGUAGE_DUPLICATE                        = 0x80157105; // returned by AddString when a language is specified more than once in a single request
        public const uint XONLINE_E_STRING_ADD_STRING_ERROR                          = 0x80157106;  // unspecified error in stringsvr add string
        public const uint XONLINE_E_STRING_GET_STRING_ERROR                          = 0x80157107;  // unspecified error in stringsvr get string
        public const uint XONLINE_E_STRING_LOAD_STRING_ERROR                         = 0x80157108;  // unspecified error in stringsvr load string
        public const uint XONLINE_E_STRING_LOG_STRING_ERROR                          = 0x80157109;  // unspecified error in stringsvr log string
        public const uint XONLINE_E_STRING_TITLE_ID_ERROR                            = 0x8015710A;  // unspecified error in stringsvr v1titleid
        public const uint XONLINE_E_STRING_VET_STRING_ERROR                          = 0x8015710B;  // unspecified error in stringsvr vet string

        //
        // Alerts Service HRESULTS                                                   = 0x801572XX
        //
        public const uint XONLINE_E_ALERTS_SUBSCRIPTION_NOT_FOUND                    = 0x80157201;   // user attempted to operate on a subscriptionid not present in the DB
        public const uint XONLINE_E_ALERTS_SUBSCRIBER_NOT_FOUND                      = 0x80157202;   // user attempted to operate on a subscriber not present in the DB

        //
        // Support (cxsuppapi) Service HRESULTS                                      = 0x801573XX
        //
        public const uint XONLINE_E_SUPPORT_ERROR                                    = 0x80157300;   // unspecified support error

        //
        // Feedback Service HRESULTS                                                 = 0x801580XX
        //
        public const uint XONLINE_E_FEEDBACK_ERROR                                   = 0x80158000;
        public const uint XONLINE_E_FEEDBACK_NULL_TARGET                             = 0x80158001;
        public const uint XONLINE_E_FEEDBACK_BAD_TYPE                                = 0x80158002;
        public const uint XONLINE_E_FEEDBACK_USER_NOT_FOUND                          = 0x80158003;
        public const uint XONLINE_E_FEEDBACK_CANNOT_LOG                              = 0x80158006;
        public const uint XONLINE_E_FEEDBACK_REVIEW_INVALID                          = 0x80158007;
        public const uint XONLINE_E_FEEDBACK_DATABASE_ERROR                          = 0x80158008;
        public const uint XONLINE_E_FEEDBACK_REVIEW_LIMIT_EXCEEDED                   = 0x80158009;
        public const uint XONLINE_E_FEEDBACK_GET_AGGREGATE_REVIEW_ERROR              = 0x8015800A;
        public const uint XONLINE_E_FEEDBACK_USER_NOT_PRESENT                        = 0x8015800B;
        public const uint XONLINE_E_FEEDBACK_SUBMIT_COMPLAINT_ERROR                  = 0x8015800C;
        public const uint XONLINE_E_FEEDBACK_SUBMIT_REVIEW_ERROR                     = 0x8015800D;

        //
        // Lists Service HRESULTS                                                    = 0x801581XX
        //
        public const uint XONLINE_E_LISTS_ERROR                                      = 0x80158100; // non-specific (catch-all) component error
        public const uint XONLINE_E_LISTS_PROPERTIES_TOO_LONG                        = 0x80158101; // list properties XML exceeds maximum length (1000)
        public const uint XONLINE_E_LISTS_INVALID_XML                                = 0x80158102; // XML failed schema validation
        public const uint XONLINE_E_LISTS_MALFORMED_XML                              = 0x80158103; // XML not well-formed
        public const uint XONLINE_E_LISTS_ID_MUST_BE_WILDCARD                        = 0x80158104; // list ID must be wildcard when list type is wildcard
        public const uint XONLINE_E_LISTS_ITEM_TOO_LONG                              = 0x80158105; // list item XML exceeds maximum length
        public const uint XONLINE_E_LISTS_DUPLICATE_IDS                              = 0x80158106; // arguments contain duplicate item IDs
        public const uint XONLINE_E_LISTS_EMPTY_PARAMETER                            = 0x80158107; // null or empty parameter array
        public const uint XONLINE_E_LISTS_NONEXISTENT_LIST_TYPE                      = 0x80158108; // nonexistent list type
        public const uint XONLINE_E_LISTS_TOO_MANY_INSTANCES                         = 0x80158109; // new list would exceed maximum instances
        public const uint XONLINE_E_LISTS_NAME_TOO_LONG                              = 0x8015810A; // list name exceeds maximum length (100)
        public const uint XONLINE_E_LISTS_NONEXISTENT_LIST                           = 0x80158110; // nonexistent list instance
        public const uint XONLINE_E_LISTS_TOO_MANY_ITEMS                             = 0x80158111; // new items would exceed maximum items
        public const uint XONLINE_E_LISTS_DUPLICATE_ITEM                             = 0x80158112; // item with given ID already exists in the list
        public const uint XONLINE_E_LISTS_NONEXISTENT_ITEM                           = 0x80158113; // nonexistent list item
        public const uint XONLINE_E_LISTS_DUPLICATE_INDEX                            = 0x80158114; // duplicate index given
        public const uint XONLINE_E_LISTS_INVALID_INDEX                              = 0x80158115; // invalid index given
        public const uint XONLINE_E_LISTS_DUPLICATE_LIST                             = 0x80158116; // user already has list with given name
        public const uint XONLINE_E_LISTS_INVALID_PAGE_SIZE                          = 0x80158117; // invalid page size (1 <= pageSize <= max results)
        public const uint XONLINE_E_LISTS_INCONSISTENT_VIEW                          = 0x80158118; // timestamp argument does not match list timestamp
        public const uint XONLINE_E_LISTS_INVALID_ORDER                              = 0x80158119; // invalid order direction (1 ascending, 2 descending)
        public const uint XONLINE_E_LISTS_API_MISMATCH                               = 0x80158120; // lists of this type should use a different API set

        public const uint XONLINE_E_LISTS_CREATE_LIST_ERROR                          = 0x80158180; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_DELETE_ITEMS_ERROR                         = 0x80158181; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_DELETE_LIST_ERROR                          = 0x80158182; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_GRANT_ACCESS_ERROR                         = 0x80158183; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_INSERT_ITEMS_ERROR                         = 0x80158184; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_MODIFY_ITEMS_ERROR                         = 0x80158185; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_MODIFY_LIST_ERROR                          = 0x80158186; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_QUERY_ITEMS_ERROR                          = 0x80158187; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_QUERY_LISTS_ERROR                          = 0x80158188; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_REVOKE_ACCESS_ERROR                        = 0x80158189; // non-specific (catch-all) api error
        public const uint XONLINE_E_LISTS_MOVE_ITEMS_ERROR                           = 0x8015818A; // non-specific (catch-all) api error

        public const uint XONLINE_E_DOWNLOAD_QUEUE_CREATE_QUEUE_ERROR                = 0x801581C0; // non-specific (catch-all) api error
        public const uint XONLINE_E_DOWNLOAD_QUEUE_DELETE_ITEMS_ERROR                = 0x801581C1; // non-specific (catch-all) api error
        public const uint XONLINE_E_DOWNLOAD_QUEUE_DELETE_QUEUE_ERROR                = 0x801581C2; // non-specific (catch-all) api error (not used)
        public const uint XONLINE_E_DOWNLOAD_QUEUE_GRANT_ACCESS_ERROR                = 0x801581C3; // non-specific (catch-all) api error
        public const uint XONLINE_E_DOWNLOAD_QUEUE_INSERT_ITEMS_ERROR                = 0x801581C4; // non-specific (catch-all) api error
        public const uint XONLINE_E_DOWNLOAD_QUEUE_MODIFY_ITEMS_ERROR                = 0x801581C5; // non-specific (catch-all) api error
        public const uint XONLINE_E_DOWNLOAD_QUEUE_MODIFY_QUEUE_ERROR                = 0x801581C6; // non-specific (catch-all) api error
        public const uint XONLINE_E_DOWNLOAD_QUEUE_QUERY_ITEMS_ERROR                 = 0x801581C7; // non-specific (catch-all) api error
        public const uint XONLINE_E_DOWNLOAD_QUEUE_QUERY_QUEUES_ERROR                = 0x801581C8; // non-specific (catch-all) api error
        public const uint XONLINE_E_DOWNLOAD_QUEUE_REVOKE_ACCESS_ERROR               = 0x801581C9; // non-specific (catch-all) api error
        public const uint XONLINE_E_DOWNLOAD_QUEUE_MOVE_ITEMS_ERROR                  = 0x801581CA; // non-specific (catch-all) api error

        //
        // Stats HRESULTS                                                            = 0x801590XX
        //
        public const uint XONLINE_E_STAT_ERROR                                       = 0x80159000;  // unspecified stat error
        public const uint XONLINE_E_STAT_BAD_REQUEST                                 = 0x80159001;  // server received incorrectly formatted request.
        public const uint XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD                = 0x80159002;  // title or leaderboard id were not recognized by the server.
        public const uint XONLINE_E_STAT_USER_NOT_FOUND                              = 0x80159003;  // user not found.
        public const uint XONLINE_E_STAT_TOO_MANY_SPECS                              = 0x80159004;  // too many stat specs in a request.
        public const uint XONLINE_E_STAT_TOO_MANY_STATS                              = 0x80159005;  // too manu stats in a spec.
        public const uint XONLINE_E_STAT_SET_FAILED_0                                = 0x80159100;  // set operation failed on spec index 0
        public const uint XONLINE_E_STAT_PERMISSION_DENIED                           = 0x80159200;  // operation failed because of credentials. UserId is not logged in or this operation is not supported in production (e.g. userId=0 in XOnlineStatReset)
        public const uint XONLINE_E_STAT_LEADERBOARD_WAS_RESET                       = 0x80159201;  // operation failed because user was logged on before the leaderboard was reset.
        public const uint XONLINE_E_STAT_INVALID_ATTACHMENT                          = 0x80159202;  // attachment is invalid.
        public const uint XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT                       = 0x00159203;  // Use XOnlineStatWriteGetResults to get a handle to upload a attachment.
        public const uint XONLINE_E_STAT_TOO_MANY_PARAMETERS                         = 0x80159204;
        public const uint XONLINE_E_STAT_TOO_MANY_PROCEDURES                         = 0x80159205;
        public const uint XONLINE_E_STAT_NOT_ENOUGH_PARAMETERS                       = 0x80159208;
        public const uint XONLINE_E_STAT_INVALID_PROCEDURE                           = 0x80159209;
        public const uint XONLINE_E_STAT_EXCEEDED_WRITE_READ_LIMIT                   = 0x8015920a;
        public const uint XONLINE_E_STAT_LEADERBOARD_READONLY                        = 0x8015920b;
        public const uint XONLINE_E_STAT_MUSIGMA_ARITHMETIC_OVERFLOW                 = 0x8015920c;
        public const uint XONLINE_E_STAT_READ_NO_SPEC                                = 0x8015920d;
        public const uint XONLINE_E_STAT_MUSIGMA_NO_GAME_MODE                        = 0x8015920e;  // no game mode found for this leaderboard
        public const uint XONLINE_E_STAT_MISSING_RESULTS                             = 0x8015920f;  // not enough results returned from lb server
        public const uint XONLINE_E_STAT_EXTRA_RESULTS                               = 0x80159210;  // too many results returned from lb server
        public const uint XONLINE_E_STAT_SERVER_NOT_FOUND                            = 0x80159211;  // server not found
        public const uint XONLINE_E_STAT_ACHIEVEMENTS_NOT_SUPPORTED                  = 0x80159212;  // achievements not supported for title/platform
        public const uint XONLINE_E_STAT_AVATAR_ASSETS_NOT_SUPPORTED                 = 0x80159213;  // avatar assets not supported for title/platform
        public const uint XONLINE_E_STAT_CONSOLE_LIST_NOT_SUPPORTED                  = 0x80159214;  // console audit list not supported for platform
        public const uint XONLINE_E_STAT_CONSOLE_LIST_EMPTY                          = 0x80159215;  // console audit list is empty

        //
        // XSUPPAPI HRESULTS                                                         = 0x8015A0XX
        //
        public const uint XSUPP_E_EMAIL_ALREADY_SENT                                 = 0x8015A000;
        public const uint XSUPP_E_INVALID_PUID_OR_SUB                                = 0x8015A001;
        public const uint XSUPP_E_INVALID_EMAIL_SENT_DATE                            = 0x8015A002;
        public const uint XSUPP_E_INVALID_SUBSCRIPTION_CODE                          = 0x8015A003;
        public const uint XSUPP_E_USER_DOES_NOT_OWN_OFFER                            = 0x8015A004;
        public const uint XSUPP_E_TOO_MANY_EXTRA_LICENSES                            = 0x8015A005;
        public const uint XSUPP_E_LICENSE_INCREMENT_GENERIC_ERROR                    = 0x8015A006;
        public const uint XSUPP_E_OWNER_PASSPORT_SWAP_CHILD_ONLY                     = 0x8015A007;
        public const uint XSUPP_E_NO_NEW_PASSPORT_SPECIFIED                          = 0x8015A008;
        public const uint XSUPP_E_USER_PASSPORT_SWAP                                 = 0x8015A009;
        public const uint XSUPP_E_OWNER_PASSPORT_SWAP                                = 0x8015A00A;
        public const uint XSUPP_E_USER_DATE_OF_BIRTH_SWAP                            = 0x8015A00B;
        public const uint XSUPP_E_NEW_PASSPORT_MEMBER_NAME_MISMATCH                  = 0x8015A00C;
        public const uint XSUPP_E_INVALID_NEW_PASSPORT_MEMBER_NAME                   = 0x8015A00D;
        public const uint XSUPP_E_MULTIPLE_CREDENTIALS_FOR_THIS_MEMBER_NAME          = 0x8015A00E;
        public const uint XSUPP_E_USER_NOT_FOUND                                     = 0x8015A00F;
        public const uint XSUPP_E_USER_MACHINE_NOT_FOUND                             = 0x8015A010;
        public const uint XSUPP_E_USER_UNIQUE_MACHINE_NOT_FOUND                      = 0x8015A011;

        //
        // Signature Service HRESULTS                                                = 0x8015b0XX
        //
        public const uint XONLINE_E_SIGNATURE_ERROR                                  = 0x8015b000;   // unspecified signature error
        public const uint XONLINE_E_SIGNATURE_VER_INVALID_SIGNATURE                  = 0x8015b001;   // presented signature does not match
        public const uint XONLINE_E_SIGNATURE_VER_UNKNOWN_KEY_VER                    = 0x8015b002;   // signature key version specified is not found among the valid signature keys
        public const uint XONLINE_E_SIGNATURE_VER_UNKNOWN_SIGNATURE_VER              = 0x8015b003;   // signature version is unknown, currently only version 1 is supported
        public const uint XONLINE_E_SIGNATURE_BANNED_XBOX                            = 0x8015b004;   // signature is not calculated or revoked because Xbox is banned
        public const uint XONLINE_E_SIGNATURE_BANNED_USER                            = 0x8015b005;   // signature is not calculated or revoked because at least one user is banned
        public const uint XONLINE_E_SIGNATURE_BANNED_TITLE                           = 0x8015b006;   // signature is not calculated or revoked because the given title and version is banned
        public const uint XONLINE_E_SIGNATURE_BANNED_DIGEST                          = 0x8015b007;   // signature is not calculated or revoked because the digest is banned
        public const uint XONLINE_E_SIGNATURE_GET_BAD_AUTH_DATA                      = 0x8015b008;   // fail to retrieve AuthData from SG, returned by GetSigningKey api
        public const uint XONLINE_E_SIGNATURE_SERVICE_UNAVAILABLE                    = 0x8015b009;   // fail to retrieve a signature server master key, returned by GetSigningKey or SignOnBehalf api
        public const uint XONLINE_E_SIGNATURE_LICENSE_NOT_ACQUIRABLE                 = 0x8015b00a;   // AcquireMediaLicenses will not be able to acquire the license without a state change (like repurchase)
        public const uint XONLINE_E_SIGNATURE_LICENSE_COUNT_EXCEEDED                 = 0x8015B00B;   // The user already has the limit of licenses allowed.
        public const uint XONLINE_E_SIGNATURE_LICENSE_TRANSFER_BAD_COMMAND           = 0x8015B00C;   // Tried to send a command that is inconsistent with the curent state of the transfer.
//      public const uint XONLINE_E_SIGNATURE_LICENSE_TRANSFER_UNAUTHORIZED          = 0x8015B00D;   // The user requesting a transfer is not authorized due to a missing profile setting.
        public const uint XONLINE_E_SIGNATURE_CERTIFICATE_INVALID                    = 0x8015B00E;   // this is what we return to the user for invalid certificates
        public const uint XONLINE_E_SIGNATURE_CERTIFICATE_USAGE_INVALID              = 0x8015B00F;   // this an internal only code
        public const uint XONLINE_E_SIGNATURE_CERTIFICATE_CHAIN_INVALID              = 0x8015B010;   // this an internal only code
        public const uint XONLINE_E_SIGNATURE_CERTIFICATE_EXPIRED                    = 0x8015B011;   // this an internal only code
        public const uint XONLINE_E_SIGNATURE_PLAYREADY_DEVICE_CERT_EMPTY            = 0x8015B012;   // The playready device certificate we generated is empty (internal only)
        public const uint XONLINE_E_SIGNATURE_PLAYREADY_DEVICE_CERT_TOO_BIG          = 0x8015B013;   // The playready device certificate we generated is too big (internal only)
        public const uint XONLINE_E_SIGNATURE_PLAYREADY_DEVICE_CERT_FAILED           = 0x8015B014;   // Failed to generate a playready device certificate. This is what we return to the caller.
        public const uint XONLINE_E_SIGNATURE_INVALID_WMRM_RSA_VERSION               = 0x8015B015;   // Bad ClientInfo Block

        // non-specific (catch-all) signature API errors
        public const uint XONLINE_E_SIGNATURE_ACKNOWLEDGE_LICENSE_DELIVERY_ERROR     = 0x8015b080; // non-specific acknowldege license delivery error
        public const uint XONLINE_E_SIGNATURE_ACQUIRE_MEDIA_LICENSES_ERROR           = 0x8015b081; // non-specific acquire media licenses error
        public const uint XONLINE_E_SIGNATURE_CREATE_CERTIFICATE_ERROR               = 0x8015b082; // non-specific create certificate error
        public const uint XONLINE_E_SIGNATURE_GET_AA_INFO_ERROR                      = 0x8015b083; // non-specific get aa info error
        public const uint XONLINE_E_SIGNATURE_GET_SIGNED_HEADER_ERROR                = 0x8015b084; // non-specific get signed header error
        public const uint XONLINE_E_SIGNATURE_GENERATE_LICENSE_RESPONSE_ERROR        = 0x8015b085; // non-specific generate license response error
        public const uint XONLINE_E_SIGNATURE_REFRESH_GAME_LICENSE_ERROR             = 0x8015b086; // non-specific refresh game license error
        public const uint XONLINE_E_SIGNATURE_TRANSFER_USER_LICENSES_ERROR           = 0x8015b087; // non-specific transfer user licenses error
        public const uint XONLINE_E_SIGNATURE_VALIDATE_CERTIFICATE_ERROR             = 0x8015b089; // non-specific validate certificate error

        //
        // Arbitration HRESULTS                                                      = 0x8015b1XX
        //
        public const uint XONLINE_E_ARBITRATION_SERVICE_UNAVAILABLE                  = 0x8015b101; // Service temporarily unavailable
        public const uint XONLINE_E_ARBITRATION_INVALID_REQUEST                      = 0x8015b102; // The request is invalidly formatted
        public const uint XONLINE_E_ARBITRATION_SESSION_NOT_FOUND                    = 0x8015b103; // The session is not found or has expired
        public const uint XONLINE_E_ARBITRATION_REGISTRATION_FLAGS_MISMATCH          = 0x8015b104; // The session was registered with different flags by another Xbox
        public const uint XONLINE_E_ARBITRATION_REGISTRATION_SESSION_TIME_MISMATCH   = 0x8015b105; // The session was registered with a different session time by another Xbox
        public const uint XONLINE_E_ARBITRATION_REGISTRATION_TOO_LATE                = 0x8015b106; // Registration came too late, the session has already been arbitrated
        public const uint XONLINE_E_ARBITRATION_NEED_TO_REGISTER_FIRST               = 0x8015b107; // Must register in seesion first, before any other activity
        public const uint XONLINE_E_ARBITRATION_TIME_EXTENSION_NOT_ALLOWED           = 0x8015b108; // Time extension of this session not allowed, or session is already arbitrated
        public const uint XONLINE_E_ARBITRATION_INCONSISTENT_FLAGS                   = 0x8015b109; // Inconsistent flags are used in the request
        public const uint XONLINE_E_ARBITRATION_INCONSISTENT_COMPETITION_STATUS      = 0x8015b10A; // Whether the session is a competition is inconsistent between registration and report
        public const uint XONLINE_E_ARBITRATION_REPORT_ALREADY_CALLED                = 0x8015b10B; // Report call for this session already made by this client
        public const uint XONLINE_E_ARBITRATION_TOO_MANY_XBOXES_IN_SESSION           = 0x8015b10C; // Only up to 255 Xboxes can register in a session
        public const uint XONLINE_E_ARBITRATION_1_XBOX_1_USER_SESSION_NOT_ALLOWED    = 0x8015b10D; // Single Xbox single user sessions should not be arbitrated
        public const uint XONLINE_E_ARBITRATION_REPORT_TOO_LARGE                     = 0x8015b10E; // The stats or query submission is too large
        public const uint XONLINE_E_ARBITRATION_INVALID_TEAMTICKET                   = 0x8015b10F; // An invalid team ticket was submitted

        //
        // Arbitration success HRESULTS
        //
        public const uint XONLINE_S_ARBITRATION_INVALID_XBOX_SPECIFIED               = 0x0015b1F0; // Invalid/duplicate Xbox specified in lost connectivity or suspicious info. Never the less, this report is accepted
        public const uint XONLINE_S_ARBITRATION_INVALID_USER_SPECIFIED               = 0x0015b1F1; // Invalid/duplicate user specified in lost connectivity or suspicious info. Never the less, this report is accepted
        public const uint XONLINE_S_ARBITRATION_DIFFERENT_RESULTS_DETECTED           = 0x0015b1F2; // Differing result submissions have been detected in this session. Never the less, this report submission is accepted

        //
        // Storage Service HRESULTS                                                  = 0x8015C0XX
        //
        public const uint XONLINE_E_STORAGE_ERROR                                    = 0x8015c000; // non-specific storage error
        public const uint XONLINE_E_STORAGE_INVALID_REQUEST                          = 0x8015c001; // Request is invalid
        public const uint XONLINE_E_STORAGE_ACCESS_DENIED                            = 0x8015c002; // Client doesn't have the rights to upload the file
        public const uint XONLINE_E_STORAGE_FILE_IS_TOO_BIG                          = 0x8015c003; // File is too big
        public const uint XONLINE_E_STORAGE_FILE_NOT_FOUND                           = 0x8015c004; // File not found
        public const uint XONLINE_E_STORAGE_INVALID_ACCESS_TOKEN                     = 0x8015c005; // Access token signature is invalid
        public const uint XONLINE_E_STORAGE_CANNOT_FIND_PATH                         = 0x8015c006; // name resolution failed
        public const uint XONLINE_E_STORAGE_FILE_IS_ELSEWHERE                        = 0x8015c007; // redirection request
        public const uint XONLINE_E_STORAGE_INVALID_STORAGE_PATH                     = 0x8015c008; // Invalid storage path
        public const uint XONLINE_E_STORAGE_INVALID_FACILITY                         = 0x8015c009; // Invalid facility code
        public const uint XONLINE_E_STORAGE_UNKNOWN_DOMAIN                           = 0x8015c00A; // Name resolver has no idea where to send you.
        public const uint XONLINE_E_STORAGE_SYNC_TIME_SKEW                           = 0x8015c00B; // SyncDomain timestamp skew
        public const uint XONLINE_E_STORAGE_SYNC_TIME_SKEW_LOCALTIME                 = 0x8015c00C; // SyncDomain timestamp appears to be localtime
        public const uint XONLINE_E_STORAGE_QUOTA_EXCEEDED                           = 0x8015c00D; // Quota exceeded for storage domain
        public const uint XONLINE_E_STORAGE_FILE_ALREADY_EXISTS                      = 0x8015c011; // File already exists and storage domain does not allow overwrites
        public const uint XONLINE_E_STORAGE_DATABASE_ERROR                           = 0x8015c012; // Unknown database error
        public const uint XONLINE_S_STORAGE_FILE_NOT_MODIFIED                        = 0x0015c013; // File hasn't been modified since given date
        public const uint XONLINE_E_STORAGE_INVALID_PATH                             = 0x8015c014; // Invalid file path
        public const uint XONLINE_E_STORAGE_TITLE_FILES_NOT_FOUND                    = 0x8015c015; // No storage files were found for the specified title

        //
        // Live Info Service HRESULTS                                                = 0x8015C1XX
        //
        public const uint XONLINE_E_LIVEINFO_ERROR                                   = 0x8015C100;
        public const uint XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG                     = 0x8015c101; // Config name is invalid
        public const uint XONLINE_E_LIVEINFO_HIVE_ERROR_LOADING_CONFIG               = 0x8015C102; // Error occured loading config
        public const uint XONLINE_E_LIVEINFO_CLIENT_ERROR                            = 0x8015C103; // General error for client failures

        //
        // Lsp HRESULTS                                                              = 0x8015C2xx
        //
        public const uint XONLINE_E_LSP_ERROR                                        = 0x8015C200;
        public const uint XONLINE_E_LSP_BUCKET_INTERFACE_CONFIG_ERROR                = 0x8015C201; // Bucket Interface not configured

        //
        // KDC Internal HRESULTS
        //
        public const uint XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY                    = 0x8015C301; // A backend resource was too busy to service the request

        //
        // Passport HRESULTS (mapped from idsapi/passport return codes) 0x8015d0XX
        //
        public const uint XONLINE_E_PASSPORT_ERROR                                   = 0x8015d000; // generic passport error for when we can't find a mapping
        public const uint XONLINE_E_PASSPORT_NAME_ALREADY_TAKEN                      = 0x8015d001; // Failed to create passport: name already taken
        public const uint XONLINE_E_PASSPORT_WRONG_NAME_OR_PASSWORD                  = 0x8015d002; // Wrong password and/or membername dose not exist.
        public const uint XONLINE_E_PASSPORT_LOCKED_OUT                              = 0x8015d003; // The credential is locked out.
        public const uint XONLINE_E_PASSPORT_FORCE_RENAME                            = 0x8015d004; // The credential is in a forced renamed state
        public const uint XONLINE_E_PASSPORT_FORCE_CHANGE_PASSWORD                   = 0x8015d005; // The password has to be changed.
        public const uint XONLINE_E_PASSPORT_FORCE_CHANGE_SQ_SA                      = 0x8015d006; // The secret question and answer has to be changed.
        public const uint XONLINE_E_PASSPORT_PASSWORD_EXPIRED                        = 0x8015d007; // The password for the account has expired.
        public const uint XONLINE_E_PASSPORT_REQUIRE_EMAIL_VALIDATION                = 0x8015d008; // The account is blocked pending email address validation.
        public const uint XONLINE_E_FORBIDDEN_WORD                                   = 0x8015d009; // String contained words that are forbidden by namespace administrator, examine input.
        public const uint XONLINE_E_PASSWORD_BLANK                                   = 0x8015d00a; // The password is blank.
        public const uint XONLINE_E_PASSWORD_TOO_SHORT                               = 0x8015d00b; // The password is too short
        public const uint XONLINE_E_PASSWORD_TOO_LONG                                = 0x8015d00c; // The password is too long
        public const uint XONLINE_E_PASSWORD_CONTAINS_MEMBER_NAME                    = 0x8015d00d; // The password contains the member name.
        public const uint XONLINE_E_PASSWORD_CONTAINS_INVALID_CHARACTERS             = 0x8015d00e; // The password contains invalid characters.
        public const uint XONLINE_E_SQ_CONTAINS_PASSWORD                             = 0x8015d00f; // The secret question contains the password.
        public const uint XONLINE_E_SA_CONTAINS_PASSWORD                             = 0x8015d010; // The answer for the secret question contains the password.
        public const uint XONLINE_E_PASSWORD_CONTAINS_SA                             = 0x8015d011; // The password validation code detected the answer to the secret question in the password.
        public const uint XONLINE_E_SQ_CONTAINS_SA                                   = 0x8015d015; // The secret question contains the answer.
        public const uint XONLINE_E_SA_TOO_SHORT                                     = 0x8015d017;
        public const uint XONLINE_E_SA_CONTAINS_SQ                                   = 0x8015d018; // The answer to the secret question contains that question.
        public const uint XONLINE_E_SA_CONTAINS_MEMBER_NAME                          = 0x8015d019; // The answer for the secret question contains the member name.
        public const uint XONLINE_E_MEMBER_NAME_TOO_SHORT                            = 0x8015d01a; // The signin name is too short.
        public const uint XONLINE_E_MEMBER_NAME_INVALID                              = 0x8015d01b; // The signin name is incomplete or has invalid characters.
        public const uint XONLINE_E_PASSPORT_INVALID_DOMAIN                          = 0x8015d01c; // Cannot create EASI passport on reserved domain (e.g. hotmail.com)
        public const uint XONLINE_E_PASSPORT_INVALID_POSTAL_CODE                     = 0x8015d01d; // The postal code specified is invalid
        public const uint XONLINE_E_PASSPORT_SQ_TOO_SHORT                            = 0x8015d01f; // Secret question is too short
        public const uint XONLINE_E_PASSPORT_SQ_TOO_LONG                             = 0x8015d020; // Secret question is too long
        public const uint XONLINE_E_PASSPORT_KIDS_ACCOUNT_NO_CONSENT                 = 0x8015d021; // The PP Kids account does not have consent
        public const uint XONLINE_E_PASSPORT_SITE_NOT_AUTHORIZED                     = 0x8015d022; // xbox live service is not authorized to call the passport api

        // errors above are translations of passport errors
        // update PassportHelper.IsUserError() as necessary
        // errors below are xonline error codes

        public const uint XONLINE_E_PASSPORT_INVALID_ID                              = 0x8015d080; // passport could not find id (passport puid)
        public const uint XONLINE_E_PASSPORT_INVALID_RESPONSE                        = 0x8015d081; // passport could not find id (passport puid)
        public const uint XONLINE_E_PASSPORT_TOO_MANY_SECRET_QUESTIONS               = 0x8015d082; // too many secret questions
        public const uint XONLINE_E_PASSPORT_TIMEOUT                                 = 0x8015d083; // timeout talking to passport
        public const uint XONLINE_E_PASSPORT_NO_SECRET_QUESTIONS                     = 0x8015d084; // no secret questions for country and language
        public const uint XONLINE_E_PASSPORT_NO_DATA                                 = 0x8015d085; // passport could not find any data to return
        public const uint XONLINE_E_PASSPORT_ASM_KEY_NOT_FOUND                       = 0x8015d086; // key sent to passport is not valid (old version, expired, etc.)


        public const uint XONLINE_E_UPS_ERROR                                        = 0x8015d100; // error talking to UPS
        public const uint XONLINE_E_UPS_TIMEOUT_ERROR                                = 0x8015d101; // timeout error talking to UPS
        public const uint XONLINE_E_UPS_GET_PROFILE_ERROR                            = 0x8015d102; // non-specific (catch-all) error calling get profile
        public const uint XONLINE_E_UPS_UPDATE_PROFILE_ERROR                         = 0x8015d103; // non-specific (catch-all) error calling update profile

        //
        //RATINGS hresults                                                           = Ox8015d2xx
        //
        public const uint XONLINE_E_RATINGS_UNKNOWNERROR                             = 0x8015D200; //Unhandled/unknownError
        public const uint XONLINE_E_RATINGS_INVALID_COUNTRY                          = 0x8015D201; //Invalid country passed
        public const uint XONLINE_E_RATINGS_INVALID_USER                             = 0x8015D203; //Invalid user not presetn in UODB
        public const uint XONLINE_E_RATINGS_INVALID_RATING                           = 0x8015D204; //Invalid Rating value (<0 or >5)
        public const uint XONLINE_E_RATINGS_INVALID_MEDIATYPE                        = 0x8015D205; //Invalid Mediatype which cannot be rated
        public const uint XONLINE_E_RATINGS_MSN_ERROR                                = 0x8015D206; //General Error saving the rating
        public const uint XONLINE_E_RATINGS_UNKNOWNCATALOG_ERROR                     = 0x8015D207; //Unknown Catalog error cannling getbasicmediainfo
        public const uint XONLINE_E_RATINGS_MULTISETTING_ERROR                       = 0x8015D208; //Error getting the Multisettign for ratings mediatypes
        public const uint XONLINE_E_RATINGS_MEDIATYPE_VALIDATION                     = 0x8015D209; //Error validatign the mediatype for ratigns
        public const uint XONLINE_E_RATINGS_ERROR_GETUSER                            = 0x8015D20A; //Error getting the user details
        public const uint XONLINE_E_RATINGS_ERROR_MEDIAGET                           = 0x8015D20B; //Error getting thr Media Information from Catalog
        public const uint XONLINE_E_RATINGS_CONTENTTYPE_SETTING_ERROR                = 0x8015D20C; //Error retrieving contentTypesetting from npdb
        public const uint XONLINE_E_RATINGS_CONTENTTYPE_MAPPING_ERROR                = 0x8015D20D; //Error mapping contentType to Mediatype
        public const uint XONLINE_E_RATINGS_MSN_CONNECTION_ERROR                     = 0x8015D20E; //Error connecting to MSN Ratings service
        public const uint XONLINE_E_RATINGS_CRON_UNKNOWN_ERROR                       = 0x8015D20F; //Unknown Error in MSNRRAverages CRON plug-in
        public const uint XONLINE_E_RATINGS_CRON_SAVE_AVERAGE_ERROR                  = 0x8015D211; //Error saving Rating averages
        public const uint XONLINE_E_RATINGS_CRON_TRANSACTION_DATE_ERROR              = 0x8015D212; //Error retrieving TransactionDate
        public const uint XONLINE_E_RATINGS_CRON_NPDB_SETTING_ERROR                  = 0x8015D213; //Error retrieving npdb setting
        public const uint XONLINE_E_RATINGS_CRON_TRANSACTION_DATE_SAVE_ERROR         = 0x8015D214; //Error saving transaction date
        public const uint XONLINE_E_RATINGS_MISSING_COUNTRY_CODE_ON_GET_MEDIA_INFO   = 0x8015D215; //GetMediaInfo invoked without specifying countryCode when retrieving user aggregate
        public const uint XONLINE_E_RATINGS_MISSING_MEDIA_ID_ON_GET_MEDIA_INFO       = 0x8015D216; //GetMediaInfo invoked with empty/null guid for media id
        public const uint XONLINE_E_RATINGS_INVALID_MEDIA                            = 0x8015D217; //Media Queried for does not exist in the catalog

        //
        //ContentIngestion WebService                                                = 0x8015d3xx
        //
        public const uint XONLINE_E_CONTENTINGESTION_UNKNOWNERROR                    = 0x8015d300; //Unhandled/Unknown Error
        public const uint XONLINE_E_CONTENTINGESTION_INVALIDARGS                     = 0x8015d301; //Invalid Argument Specified


        //
        // Reflector HRESULTS                                                        = 0x8015d4xx
        //
        public const uint XONLINE_E_REFLECTOR_GENERIC_ERROR                          = 0x8015D400; // Generic error
        public const uint XONLINE_E_REFLECTOR_NO_TOKEN                               = 0x8015D401; // The user does not have a token for the specified network Id


        //
        //MigrateUser HRESULTS                                                       = 0x8015d5xx
        //
        public const uint XONLINE_E_MIGRATEUSER_GENERIC_ERROR                        = 0x8015D500; // generic error
        public const uint XONLINE_E_MIGRATEUSER_USER_DOES_NOT_EXIST_ERROR            = 0x8015D501; // specified user does not exist
        public const uint XONLINE_E_MIGRATEUSER_FAILED_TO_LOAD_USER_ERROR            = 0x8015D502; // failed to load the user for some reason.
        public const uint XONLINE_E_MIGRATEUSER_FAILED_TO_WRITE_XML_ERROR            = 0x8015D503; // failed to write the user's data to xml for some reason.
        public const uint XONLINE_E_MIGRATEUSER_FAILED_TO_READ_XML_ERROR             = 0x8015D504; // failed to read the user's data from xml for some reason.
        public const uint XONLINE_E_MIGRATEUSER_FAILED_TO_CREATE_USER_ERROR          = 0x8015D505; // failed to create the user for some reason.
        public const uint XONLINE_E_MIGRATEUSER_USER_ALREADY_EXISTS_ERROR            = 0x8015D506; // specified user already exists
        public const uint XONLINE_E_MIGRATEUSER_WRITE_TO_PROD_ERROR                  = 0x8015D507; // can't write a user to prod

        //TESTFD hresults                                                            = 0x8015d6xx
        //
        public const uint XONLINE_E_TESTFD_GENERIC_ERROR                             = 0x8015D600; // generic error
        public const uint XONLINE_E_TESTFD_API_NOT_AVAILABLE_ERROR                   = 0x8015D601; // insufficient permissions to access this API
        public const uint XONLINE_E_TESTFD_INVALID_DATABASE_ERROR                    = 0x8015D602; // database specified could not be found
        public const uint XONLINE_E_TESTFD_INVALID_TABLE_ERROR                       = 0x8015D603; // table specified could not be found
        public const uint XONLINE_E_TESTFD_INVALID_COLUMN_ERROR                      = 0x8015D604; // column specified could not be found
        public const uint XONLINE_E_TESTFD_INVALID_VALUE_ERROR                       = 0x8015D605; // value for specified column invalid
        public const uint XONLINE_E_TESTFD_INVALID_SQL_ERROR                         = 0x8015D606; // invalid sql statement
        public const uint XONLINE_E_TESTFD_BAD_COMMAND_ERROR                         = 0x8015D607; // command failed
        public const uint XONLINE_E_TESTFD_COMMAND_TIMEOUT_ERROR                     = 0x8015D608; // command took longer than expected to run
        public const uint XONLINE_E_TESTFD_BAD_PARTITION_ERROR                       = 0x8015D609; // invalid partition parameter
        public const uint XONLINE_E_TESTFD_BAD_PARTITION_HASH_TYPE_ERROR             = 0x8015D60A; // invalid partition hashtype parameter
        public const uint XONLINE_E_TESTFD_SQL_NO_VALUE_ERROR                        = 0x8015D60B; // no value returned for a sql query
        public const uint XONLINE_E_TESTFD_NOT_ENOUGH_TITLES_PROPPED                 = 0x8015D60C; // not enough titles are propped to the environment to fufil the request

        // Social query HRESULTs
        public const uint XONLINE_E_SOCIAL_QUERY_GENERIC_ERROR                       = 0x8015D700; // generic error

        //Cert Grabber hresults                                                      = 0x8015d8xx

        //
        public const uint XONLINE_E_CERT_GRABBER_FAILED_TO_GET_NEW_CERT              = 0x8015D800; // failed to query/retrieve the latest cert
        public const uint XONLINE_E_CERT_GRABBER_FAILED_TO_PARSE_NEW_CERT            = 0x8015D801; // failed to parse the latest cert
        public const uint XONLINE_E_CERT_GRABBER_FAILED_TO_UPDATE_CERT               = 0x8015D802; // failed to update npdb with the latest cert

        //XTOU hresults                                                              = 0x8015d9xx
        //
        public const uint XONLINE_E_XTOU_GETTERMSOFUSE_GENERIC_ERROR                 = 0x8015D900; // generic error for GetTermsOfUse
        public const uint XONLINE_E_XTOU_GETTERMSOFUSE_URL_PARSE_ERROR               = 0x8015D901; // GetTermsOfUse failed to parse the URL
        public const uint XONLINE_E_XTOU_GETTERMSOFUSE_URL_GET_FILE_ERROR            = 0x8015D902; // GetTermsOfUse failed to retrieve a TOU file from the database
        public const uint XONLINE_E_XTOU_GETLANGUAGESFORCOUNTRY_GENERIC_ERROR        = 0x8015D903; // generic error for GetLanguagesForCountry

        //
        // XSTS HRESULTS                                                             = 0x8015DAxx
        //
        public const uint XONLINE_E_XSTS_RST_ACTASSTS                                = 0x8015DA00; // Invalid RST ActAs
        public const uint XONLINE_E_XSTS_RST_ADDITIONALCONTEXT                       = 0x8015DA01; // Invalid RST AdditionalContext
        public const uint XONLINE_E_XSTS_RST_CANCELTARGET                            = 0x8015DA02; // Invalid RST CancelTarget
        public const uint XONLINE_E_XSTS_RST_CLIENTPSEUDONYM                         = 0x8015DA03; // Invalid RST ClientPseudonym
        public const uint XONLINE_E_XSTS_RST_COMPUTEDKEYALGORITHM                    = 0x8015DA04; // Invalid RST ComputedKeyAlgorithm
        public const uint XONLINE_E_XSTS_RST_DELEGATABLE                             = 0x8015DA05; // Invalid RST Delegatable
        public const uint XONLINE_E_XSTS_RST_DELEGATETO                              = 0x8015DA06; // Invalid RST DelegateTo
        public const uint XONLINE_E_XSTS_RST_DISPLAYTOKENLANGUAGE                    = 0x8015DA07; // Invalid RST DisplayTokenLanguage
        public const uint XONLINE_E_XSTS_RST_ENCRYPTION                              = 0x8015DA08; // Invalid RST Encryption
        public const uint XONLINE_E_XSTS_RST_FORWARDABLE                             = 0x8015DA09; // Invalid RST Forwardable
        public const uint XONLINE_E_XSTS_RST_INFORMATIONCARDREFERENCE                = 0x8015DA0A; // Invalid RST InformationCardReference
        public const uint XONLINE_E_XSTS_RST_ISSUER                                  = 0x8015DA0B; // Invalid RST Issuer
        public const uint XONLINE_E_XSTS_RST_ONBEHALFOF                              = 0x8015DA0C; // Invalid RST OnBehalfOf
        public const uint XONLINE_E_XSTS_RST_PARTICIPANTS                            = 0x8015DA0D; // Invalid RST Participants
        public const uint XONLINE_E_XSTS_RST_PROOFENCRYPTION                         = 0x8015DA0E; // Invalid RST ProofEncryption
        public const uint XONLINE_E_XSTS_RST_RENEWING                                = 0x8015DA0F; // Invalid RST Renewing
        public const uint XONLINE_E_XSTS_RST_RENEWTARGET                             = 0x8015DA10; // Invalid RST RenewTarget
        public const uint XONLINE_E_XSTS_RST_REQUESTDISPLAYTOKEN                     = 0x8015DA11; // Invalid RST RequestDisplayToken
        public const uint XONLINE_E_XSTS_RST_SECONDARYPARAMETERS                     = 0x8015DA12; // Invalid RST SecondaryParameters
        public const uint XONLINE_E_XSTS_RST_VALIDATETARGET                          = 0x8015DA13; // Invalid RST ValidateTarget

        public const uint XONLINE_E_XSTS_RST_ALLOWPOSTDATING                         = 0x8015DA20; // Invalid RST AllowPostdating
        public const uint XONLINE_E_XSTS_RST_APPLIESTO                               = 0x8015DA21; // Invalid RST AppliesTo 
        public const uint XONLINE_E_XSTS_RST_APPLIESTO_BY_WIF                        = 0x80131940; // AppliesTo is deemed invalid by WIF (Added for documentation purposes only, do not use in code)
        public const uint XONLINE_E_XSTS_RST_AUTHENTICATIONTYPE                      = 0x8015DA22; // Invalid RST AuthenticationType
        public const uint XONLINE_E_XSTS_RST_BINARYEXCHANGE                          = 0x8015DA23; // Invalid RST BinaryExchange
        public const uint XONLINE_E_XSTS_RST_CANONICALIZATIONALGORITHM               = 0x8015DA24; // Invalid RST CanonicalizationAlgorithm
        public const uint XONLINE_E_XSTS_RST_ENCRYPTIONALGORITHM                     = 0x8015DA25; // Invalid RST EncryptionAlgorithm
        public const uint XONLINE_E_XSTS_RST_ENCRYPTWITH                             = 0x8015DA26; // Invalid RST EncryptWith
        public const uint XONLINE_E_XSTS_RST_ENTROPY                                 = 0x8015DA27; // Invalid RST Entropy
        public const uint XONLINE_E_XSTS_RST_KEYSIZEINBITS                           = 0x8015DA28; // Invalid RST KeySizeInBits
        public const uint XONLINE_E_XSTS_RST_KEYTYPE                                 = 0x8015DA29; // Invalid RST KeyType
        public const uint XONLINE_E_XSTS_RST_KEYWRAPALGORITHM                        = 0x8015DA2A; // Invalid RST KeyWrapAlgorithm
        public const uint XONLINE_E_XSTS_RST_LIFETIME                                = 0x8015DA2B; // Invalid RST Lifetime
        public const uint XONLINE_E_XSTS_RST_REPLYTO                                 = 0x8015DA2C; // Invalid RST ReplyTo
        public const uint XONLINE_E_XSTS_RST_REQUESTTYPE                             = 0x8015DA2D; // Invalid RST RequestType
        public const uint XONLINE_E_XSTS_RST_SIGNATUREALGORITHM                      = 0x8015DA2E; // Invalid RST SignatureAlgorithm
        public const uint XONLINE_E_XSTS_RST_SIGNWITH                                = 0x8015DA2F; // Invalid RST SignWith
        public const uint XONLINE_E_XSTS_RST_TOKENTYPE                               = 0x8015DA30; // Invalid RST TokenType
        public const uint XONLINE_E_XSTS_RST_USEKEY                                  = 0x8015DA31; // Invalid RST UseKey

        public const uint XONLINE_E_XSTS_CONFIGURATIONPROVIDER_LOAD                  = 0x8015DA40; // Error in configuration provider loading XSts configuration data
        public const uint XONLINE_E_XSTS_LOADCONFIGURATION                           = 0x8015DA41; // General failure loading XSts configuration
        public const uint XONLINE_E_XSTS_CONFIGURATION_NOAPPIESTOES                  = 0x8015DA42; // Configuration data does not contain any AppliesToes or could not be loaded
        public const uint XONLINE_E_XSTS_CONFIGURATION_NOCLAIMPROVIDERS              = 0x8015DA43; // Configuration data does not contain any Claim Providers or could not be loaded
        public const uint XONLINE_E_XSTS_APPLIESTO_NOTFOUND                          = 0x8015DA44; // Token requested for an AppliesTo XSts is not configured to support
        public const uint XONLINE_E_XSTS_PRINCIPAL_NOTAUTHORIZED                     = 0x8015DA45; // Principal not authorized
        public const uint XONLINE_E_XSTS_DELEGATION_NOTAUTHORIZED_NO_CERTCLAIM       = 0x8015DA46; // Delegation operation invalid. No client cert claim.
        public const uint XONLINE_E_XSTS_DELEGATION_NOTAUTHORIZED_MULTIPLE_CERTCLAIMS = 0x8015DA47; // Delegation operation invalid. Multiple client cert claims.
        public const uint XONLINE_E_XSTS_DELEGATION_NOTAUTHORIZED_CLIENTCERT_SALT_MISMATCH = 0x8015DA48; // Delegation operation invalid. Delegation token to client certificate mismatch.
        public const uint XONLINE_E_XSTS_DELEGATION_NOTAUTHORIZED_NO_PRINCIPAL       = 0x8015DA49; // Delegation operation invalid. No principal.
        public const uint XONLINE_E_XSTS_DELEGATION_NOTAUTHORIZED_HASXUID            = 0x8015DA4A; // Delegation operation invalid. Principal already has a xuid.
        public const uint XONLINE_E_XSTS_DELEGATION_NOTAUTHORIZED_HASPUID            = 0x8015DA4B; // Delegation operation invalid. Principal already has a puid.

        public const uint XONLINE_E_XSTS_CONFIG_CP_INVALID                           = 0x8015DA50; // The claim provider descriptor is empty or null
        public const uint XONLINE_E_XSTS_CONFIG_CP_TYPE_INVALID                      = 0x8015DA51; // The claim provider type name is empty or null
        public const uint XONLINE_E_XSTS_CONFIG_CP_ASSEMBLY_INVALID                  = 0x8015DA52; // The claim provider assembly name is empty or null
        public const uint XONLINE_E_XSTS_CONFIG_CP_LOAD_ERROR                        = 0x8015DA53; // The claim provider type could not be loaded from the claim provider assembly
        public const uint XONLINE_E_XSTS_CONFIG_CP_CLAIM_TYPE_NOT_SUPPORTED          = 0x8015DA54; // The claim provider does not support one of the configured claim types
        public const uint XONLINE_E_XSTS_CONFIG_CP_DUPLICATE_CLAIM_TYPE              = 0x8015DA55; // Multiple claim providers offer the same claim type
        
        public const uint XONLINE_E_XSTS_CONFIG_RP_CLAIM_TYPE_NOT_SUPPORTED          = 0x8015DA60; // No claim providers offers the claim configured for the relying party        
        public const uint XONLINE_E_XSTS_ATCTCP_ACQUIRE_FAILURE                      = 0x8015DA61; // Failed to acquire valid ATCTCP configuration

        public const uint XONLINE_E_XSTS_TITLE_NOTVALID_NO_CERTCLAIM                 = 0x8015DA70; // Title claim invalid. No client cert claim
        public const uint XONLINE_E_XSTS_TITLE_NOTVALID_MULTIPLE_CERTCLAIMS          = 0x8015DA71; // Title claim invalid. Multiple client cert claims
        public const uint XONLINE_E_XSTS_TITLE_NOTVALID_UNTRUSTED_CALLER             = 0x8015DA72; // Title claim invalid. Not a trusted caller
        public const uint XONLINE_E_XSTS_TITLE_NOTVALID_UNTRUSTED_DEVICE             = 0x8015DA73; // Title claim invalid. Not a trusted device
        public const uint XONLINE_E_XSTS_TITLEID_PARSE_FAILURE                       = 0x8015DA74; // Could not parse TitleId
        public const uint XONLINE_E_XSTS_TITLEVERSION_PARSE_FAILURE                  = 0x8015DA75; // Could not parse TitleVersion
        public const uint XONLINE_E_XSTS_CLIENTVERSION_PARSE_FAILURE                 = 0x8015DA76; // Could not parse ClientVersion
        
        public const uint XONLINE_E_XSTS_PROVIDER_GETOUTPUTCLAIMSIDENTITY            = 0x8015DB00; // Exception calling Provider IClaimProvider::GetOutputClaimsIdentity
        public const uint XONLINE_E_XSTS_PROVIDER_SERVICEHOSTOPENED                  = 0x8015DB01; // Exception calling Provider IClaimProvider::ServiceHostOpened
        public const uint XONLINE_E_XSTS_PROVIDER_SERVICEHOSTCLOSED                  = 0x8015DB02; // Exception calling Provider IClaimProvider::ServiceHostClosed

        //
        // Passport RPS HRESULTS
        //
        public const uint XONLINE_E_RPS_NOT_INITIALIZED                              = 0x8015e200; // RPS is not initialized. Other RPS methods can be called only after the RPS.Initialize method has succeeded.
        public const uint XONLINE_E_RPS_FAILED_TO_CREATE_DOM                         = 0x8015e201; // Failed to create DOM object.
        public const uint XONLINE_E_RPS_INTERNAL_ERROR                               = 0x8015e202; // Internal program or unexpected error. Could also be caused by programming or configuration error.
        public const uint XONLINE_E_RPS_INVALID_OBJECT_ID                            = 0x8015e203; // The object ID is invalid. This condition can be caused by an internal RPS error or an error from a custom component.
        public const uint XONLINE_E_RPS_OBJECT_ID_CANNOT_OVERWRITE                   = 0x8015e204; // The object ID cannot be overridden. Custom component only: this error is caused by an attempt to override an object that cannot be overridden.
        public const uint XONLINE_E_RPS_FAILED_TO_TLS                                = 0x8015e205; // TLS (thread local storage) call failed. The system is in a bad state. TlsAlloc failed.
        public const uint XONLINE_E_RPS_XML_FILE_ERROR                               = 0x8015e206; // XML file error. RPS has encountered an invalid XML configuration file.
        public const uint XONLINE_E_RPS_READ_ONLY                                    = 0x8015e207; // Property is read only. This error is caused by an attempt to write to a read-only property bag.
        public const uint XONLINE_E_RPS_SERVER_CONFIG_ALREADY_INITTED                = 0x8015e208; // The server configuration has already been initialized. This condition is caused by an internal RPS error.
        public const uint XONLINE_E_RPS_INVALIDCONFIG                                = 0x8015e209; // Invalid configuration.
        public const uint XONLINE_E_RPS_CERT_NOT_FOUND                               = 0x8015e20a; // Certificate cannot be found. A certificate required for the operation was not found.
        public const uint XONLINE_E_RPS_SKIBUFFER_TOO_SMALL                          = 0x8015e20b; // Buffer for subject key identifier (SKI) is too small. This condition is caused by an internal RPS error or an invalid certificate with a large SKI.
        public const uint XONLINE_E_RPS_FILE_TOO_LARGE                               = 0x8015e20c; // File is too large. This condition is caused by large certificate file. The maximum size is 512 kilobytes.
        public const uint XONLINE_E_RPS_INVALID_DATATYPE                             = 0x8015e20d; // Data type is invalid. The data type is different from the expected data type.
        public const uint XONLINE_E_RPS_MORE_DATA                                    = 0x8015e20e; // Insufficient data buffer.
        public const uint XONLINE_E_RPS_INVALID_SIGNATURE                            = 0x8015e20f; // Signatures do not match.
        public const uint XONLINE_E_RPS_ENCRYPTEDKEY_TOO_LARGE                       = 0x8015e211; // The encrypted key data is too large. The maximum size is 1024 bytes.
        public const uint XONLINE_E_RPS_DATA_INTEGRITY_CHECK_FAILED                  = 0x8015e212; // The data integrity check failed. There was a hash mismatch.
        public const uint XONLINE_E_RPS_CERT_WITHOUT_PRIVATE_KEY                     = 0x8015e214; // The certificate used for decryption did not have private key.
        public const uint XONLINE_E_RPS_NET_CONFIG_CACHE_ALREADY_INITTED             = 0x8015e215; // Network configuration cache has already been initialized. Caused by an internal RPS error.
        public const uint XONLINE_E_RPS_DOMAIN_ATTRIBUTE_NOT_FOUND                   = 0x8015e216; // The requested domain attribute was not found in RPSNetwork.xml.
        public const uint XONLINE_E_RPS_INVALIDDATA                                  = 0x8015e217; // The data to pack or unpack is not valid RPS data.
        public const uint XONLINE_E_RPS_TICKET_NOT_INITIALIZED                       = 0x8015e218; // Ticket was not initialized.
        public const uint XONLINE_E_RPS_TICKET_CANNOT_BE_INITIALIZED_MORE_THAN_ONCE  = 0x8015e219; // Ticket has already been initialized. A ticket object cannot be reused.
        public const uint XONLINE_E_RPS_SAML_ASSERTION_MISSINGDATA                   = 0x8015e21a; // A SAML assertion or WebSSO ticket is missing a data member. Invalid assertion.
        public const uint XONLINE_E_RPS_INVALID_TIMEWINDOW                           = 0x8015e21b; // Invalid time window. The time window parameter in the site configuration or supplied as an input parameter is either too large or too small.
        public const uint XONLINE_E_RPS_HTTP_BODY_REQUIRED                           = 0x8015e21d; // The HTTP body is required to authenticate. The application should call the method again with the HTTP body.
        public const uint XONLINE_E_RPS_INVALID_TICKET_TYPE                          = 0x8015e21e; // The ticket type is invalid. This condition could be caused by an incorrect ticket type or a switching of the RPSAuth and RPSSecAuth cookies.
        public const uint XONLINE_E_RPS_INVALID_SLIDINGWINDOW                        = 0x8015e21f; // Sliding time window is invalid. The input parameter for the sliding time window must be smaller than the parameter for the time window. These values can come from site configuration or method arguments.
        public const uint XONLINE_E_RPS_REASON_INVALID_AUTHMETHOD                    = 0x8015e220; // The Validate call failed because the AuthMethod check failed.
        public const uint XONLINE_E_RPS_NO_SUCH_PROFILE_ATTRIBUTE                    = 0x8015e222; // The attribute index requested is greater than the attribute count in the profile schema.
        public const uint XONLINE_E_RPS_INVALID_PROFILESCHEMA_TYPE                   = 0x8015e223; // The data type requested is not defined in the profile schema. The data type is not supported.
        public const uint XONLINE_E_RPS_FAILED_DOWNLOAD                              = 0x8015e224; // The RPS service failed to download RPSNetwork.xml.
        public const uint XONLINE_E_RPS_INVALID_SITEID                               = 0x8015e226; // The SiteId does not match the Ticket TargetId or audience.
        public const uint XONLINE_E_RPS_BASE64DECODE_FAILED                          = 0x8015e227; // Failed to do base64 decoding.
        public const uint XONLINE_E_RPS_REASON_TIMEWINDOW_EXPIRED                    = 0x8015e228; // The Validate call failed because the time window expired.
        public const uint XONLINE_E_RPS_REASON_SLIDINGWINDOW_EXPIRED                 = 0x8015e229; // The Validate call failed because the sliding time window expired.
        public const uint XONLINE_E_RPS_CERT_INVALID_KEY_SPEC                        = 0x8015e22a; // The certificate private key has an invalid key spec. The key spec should be AT_KEYEXCHANGE.
        public const uint XONLINE_E_RPS_INTERNAL_ERROR_CODE_UNSET_IN_EXCEPTION       = 0x8015e22b; // Internal program error.
        public const uint XONLINE_E_RPS_REASON_INVALID_AUTHINSTANT_DATATYPE          = 0x8015e22c; // An invalid AuthInstant data type was encountered during time-window validation.
        public const uint XONLINE_E_RPS_REASON_HTTPS_OR_ENCRYPTED_TICKET_NEEDED      = 0x8015e22d; // HTTPS or an encrypted ticket is needed.
        public const uint XONLINE_E_RPS_REASON_INCORRECT_IV_BYTES                    = 0x8015e22e; // HTTPS or an encrypted ticket is needed.
        public const uint XONLINE_E_RPS_REASON_PASSPORT_F_ERROR_ENCOUNTERED          = 0x8015e22f; // Passport f-code error was encountered in the query string.
        public const uint XONLINE_E_RPS_NO_SESSION_KEY                               = 0x8015e230; // There is no session key in the ticket.
        public const uint XONLINE_E_RPS_INVALID_COOKIE_NAME                          = 0x8015e231; // The reserved cookie name is specified.
        public const uint XONLINE_E_RPS_INVALID_AUTHPOLICY                           = 0x8015e232; // The AuthPolicy parameter in site configuration or input parameter is invalid or missing. Check the RPSNetwork.xml file for valid AuthPolicy names.
        public const uint XONLINE_E_RPS_INVALID_ENCRYPT_ALGID                        = 0x8015e233; // The encryption method algId is invalid.
        public const uint XONLINE_E_RPS_REASON_POST_TICKET_TIMEWINDOW_EXPIRED        = 0x8015e234; // Post ticket time window expired. Ticket could be reposted.
        public const uint XONLINE_E_RPS_TICKET_HAS_NO_SESSIONKEY                     = 0x8015e235; // The ticket does not have a session key.
        public const uint XONLINE_E_RPSDATA_DATA_TOO_LARGE                           = 0x8015e400; // The data is larger than the RPSData limit.
        public const uint XONLINE_E_RPSDATA_INVALID_DATATYPE                         = 0x8015e401; // The data type in the data schema is not supported.
        public const uint XONLINE_E_RPSDATA_MORE_DATA                                = 0x8015e402; // The data buffer is insufficient.
        public const uint XONLINE_E_RPSDATA_INVALID_DATAOFFSET                       = 0x8015e403; // The data offset is too large or invalid.
        public const uint XONLINE_E_RPSDATA_INVALIDDATA                              = 0x8015e404; // The data is invalid.
        public const uint XONLINE_E_PP_E_RPS_TICKET_HAS_NO_OFFERACTIONS              = 0x8015e405; // The ticket does not have any offerActions.
        public const uint XONLINE_E_PP_E_RPS_REASON_INVALID_OFFERACTIONS_DATATYPE    = 0x8015e406; // Invalid offerActions data type encountered during validation.
        public const uint XONLINE_E_PP_E_RPS_REASON_OFFERACTIONS_INVALID             = 0x8015e407; // All the offerActions provided in the property bag cannot be validated for the token.
        public const uint XONLINE_E_PP_E_RPS_NO_OFFERACTIONS                         = 0x8015e408; // No offerActions were provided for validating consent.
        public const uint XONLINE_E_PP_E_RPS_REASON_INVALID_ISSUEINSTANT_DATATYPE    = 0x8015e409; // Invalid IssueInstant encountered during validation.
        public const uint XONLINE_E_PP_E_RPS_REASON_INVALID_EXPIRYTIME_DATATYPE      = 0x8015e40a; // Invalid ExpiryTime data type encountered during validation.

        public const uint XONLINE_E_PP_E_RPS_NOT_ALL_OFFER_ACTIONS_CONSENTED         = 0x8015e40b; // Not a true Passport error code: Not all offer actions have been consented
        public const uint XONLINE_E_PP_E_RPS_REASON_APPID_NOT_IN_ALLOWLIST           = 0x8015e40c; // Not a true Passport error code: Delegation token AppId not in allowlist

        //
        //
        // NOTE: For new services, please use a range of 100 return codes, preferably between some existing services
        //
        //


        //
        // Billing Service HRESULTS                                                  = 0x80160000 - 0x8016FFFF
        //

        // IMPORTANT: DO NOT INTRODUCE ANY HRESULT VALUES IN THE RANGE: 0x80160000-0x8016ffff!
        //
        // The const definitions for the SCS/Billing HRESULTS are no longer defined here
        // but instead are autogenerated from the SCS bdkerror.xml file using an XSL script.
        //
        // Previously, this list was hand-generated or built from quick-and-dirty Perl script
        // that was not part of the build environment.  By making sure these errors are
        // always generated from the errors defined by current SCS SDK, the Xbox translations
        // of those errors should never lag too far behind SCS.
        //

        // Unfortunately, two Xbox-specific errors were introduced into this range which the
        // client now has a dependency on.  At present, SCS is not returning either of these
        // two error codes but if they ever do, code will need to be introduced to the BdkError
        // constructor to recognize and re-map them or there will be a potential ambiguity as to
        // what this error actually means.
        public const uint XONLINE_E_BILLING_PAYMENT_INSTRUMENT_CHANGES_RESTRICTED                  = 0x8016148b;  // Payment instrument changes are restricted through user (or tier or offer) privilege
        public const uint XONLINE_E_BILLING_PASSPORT_SWITCHING_RESTRICTED                          = 0x8016148c;  // Payment instrument changes are restricted through user (or tier or offer) privilege

        //
        // Private server-internal HRESULTS (never exposed to clients)
        // (range of 0x8017xxxx)
        //
        public const uint XONLINE_E_PUID_IS_MACHINE     = 0x80170000;

        // tools management server
        public const uint TOOLS_SERVER_E_FILE_NOT_FOUND                              = 0x80170100; // tools service failed to find a file on file share to be propped to the data center
        public const uint TOOLS_SERVER_E_SD_ADD_FAILED                               = 0x80170101; // tools service failed to add a file to title manager repository
        public const uint TOOLS_SERVER_E_SD_SUBMIT_FAILED                            = 0x80170102; // tools service failed to submit a file into title manager repository
        public const uint TOOLS_SERVER_E_TMR_STATS                                   = 0x80170103; // title manager failed to prop the package
        public const uint TOOLS_SERVER_E_INTERRUPTED_TASK                            = 0x80170104; // tools service was stopped while processing a job. The job should be rolled back manually
        public const uint TOOLS_SERVER_E_INVALID_TITLE_ID                            = 0x80170105; // tools service cannot process the job because title id is invalid

        //
        // livecache hresult (not exposed to consoles)                               = 0x80171xxx
        //
        public const uint XONLINE_E_LIVECACHE_EMPTY_RESULT                           = 0x80171001; // live service replied with empty result, this should not happen
        public const uint XONLINE_E_LIVECACHE_FORWARD_FAILED                         = 0x80171002; // failed to forward the request to live service: failed to connect or not getting response
        public const uint XONLINE_E_LIVECACHE_OFFLINE                                = 0x80171003; // the requested service has been turned off at livecache
        public const uint XONLINE_E_LIVECACHE_USER_OVERHEAT                          = 0x80171004; // too many requests from this same user within the current hour
        public const uint XONLINE_E_LIVECACHE_INEXIST_KEY                            = 0x80171005; // the key specified in LoadData request was not found, timed out?
        public const uint XONLINE_E_LIVECACHE_MAX_HEADER_COLLECTION_LIMIT            = 0x80171006; // max header limit exceeded.


        //
        // wcmusic hresults (exposed to mtv, not consoles)                              = 0x80172xxx
        //
        public const uint XONLINE_E_WCMUSIC_TEST_FAULT                                  = 0x80172000; // returned by TestConnection in order to test throwing faults
        public const uint XONLINE_E_WCMUSIC_ACCOUNT_SUSPENDED                           = 0x80172001; // returned by orderItems if account is suspended because of unconfirmed free trial
        public const uint XONLINE_E_WCMUSIC_INSUFFICIENT_BALANCE                        = 0x80172002; // returned by orderItems if no points available
        public const uint XONLINE_E_WCMUSIC_ITEM_ALREADY_PURCHASED                      = 0x80172003; // returned by orderItems if repurchaseOverride is false, which it never is currently
        public const uint XONLINE_E_WCMUSIC_ITEM_UNAVAILABLE                            = 0x80172004; // returned by orderItems if the component is unavailable from MusicNet
        public const uint XONLINE_E_WCMUSIC_TOO_MANY_ITEMS                              = 0x80172005; // returnded by orderItems if item count > 100
        public const uint XONLINE_E_WCMUSIC_NOT_SUSPENDED_BY_PARTNER                    = 0x80172006; // returned by orderItems if account is suspended manually by Customer Service Rep, or returned by resumeAccount if account is suspended manually by a Customer Service Rep
        public const uint XONLINE_E_WCMUSIC_ACCOUNT_NOT_ELIGIBLE                        = 0x80172007; // returned by AuthenticateAccount if user is not eligible for the Argo service due to country, age, restrictions, etc.
        public const uint XONLINE_E_WCMUSIC_ACCOUNT_NOT_PROVISIONED                     = 0x80172008; // returned by AuthenticateAccount if user has not been provisioned for Argo service
        public const uint XONLINE_E_WCMUSIC_INVALID_ARGUMENT                            = 0x80172009; // returned when an argument passed in to the API was not allowed/expected.
        public const uint XONLINE_E_WCMUSIC_TRANSACTION_PENDING                         = 0x8017200A; // returned from OrderItems when something went wrong and the purchase transaction is in an inderterminate state.  Calling GetOrderByExternalOrderId should be called to get the updated status on the transaction.
        public const uint XONLINE_E_WCMUSIC_DUPLICATE_EXTERNAL_ORDER_ID                 = 0x8017200B; // returned from OrderItems if a duplicate orderId was passed into wcmusic.  Calling GetOrderByExternalOrderId should be called to get the updated status on that transaction, if needed.  Otherwise a new externalOrderID needs to be generated.
        public const uint XONLINE_E_WCMUSIC_RPS_TICKET_EXPIRED                          = 0x8017200C; // returned from AuthenticateAccount when the Passport RPS ticket has expired
        public const uint XONLINE_E_WCMUSIC_INVALID_RETAILER_ID                         = 0x8017200D; // returned by any API that takes a retailerID, if the value specified was not expected
        public const uint XONLINE_E_WCMUSIC_MAX_CONSUMPTION_EXCEEDED                    = 0x8017200E; // returned by orderItems if the maximum number of points (defined by DMP policy) has been reached for the user making the purchase
        public const uint XONLINE_E_WCMUSIC_ACCOUNT_REQUIRES_MANAGEMENT                 = 0x8017200F; // returned if the account is otherwise disabled, banned, suspended, etc. and requires management on Argo.com
        public const uint XONLINE_E_WCMUSIC_ACCOUNT_INVALID_USER                        = 0x80172010; // returned if the RPS ticket is valid but for a user without an account
        public const uint XONLINE_E_WCMUSIC_MUSICNET_ERROR                              = 0x80172011; // returned if there was some sort of error returned from MusicNet
        public const uint XONLINE_E_WCMUSIC_MUSICNET_COMMUNICATION_ERROR                = 0x80172012; // returned if there was communication error talking to musicnet


        //
        // Sts hresults                                                                 = 0x80173xxx
        //
        public const uint XONLINE_E_STS_ERROR                                           = 0x80173000; // Unsepecified STS error
        public const uint XONLINE_E_STS_CONFIGURATION_ERROR                             = 0x80173001; // STS configuration error
        public const uint XONLINE_E_STS_INVALID_ARGUMENT                                = 0x80173002; // STS invalid argument error
        public const uint XONLINE_E_STS_INVALID_PLATFORM_TYPE                           = 0x80173003; // STS token requested for unsupported platform type
        public const uint XONLINE_E_STS_XSTSTOKEN_NULL                                  = 0x80173004; // GetXStsToken returned NULL token
        public const uint XONLINE_E_STS_GETXSTSTOKEN_ERROR                              = 0x80173005; // GetXStsToken caught exception


        //
        // ConfigDB hresults                                                            = 0x80174xxx
        //
        public const uint XONLINE_E_CONFIGDB_INVALID_COMPONENT                          = 0x80174000; // Caller specified a component name that does not exist in t_components
        public const uint XONLINE_E_CONFIGDB_INVALID_INSTANCE                           = 0x80174001; // Caller specified an instance name that does not exist in t_instances
        public const uint XONLINE_E_CONFIGDB_NO_DEFAULT_INSTANCE                        = 0x80174002; // This operation cannot be completed without a default instance specified in t_instances
        public const uint XONLINE_E_CONFIGDB_INVALID_SERVER                             = 0x80174003; // Caller specified a server name that does not exist in t_servers
        public const uint XONLINE_E_CONFIGDB_INVALID_SETTING                            = 0x80174004; // Caller specified a setting name that does not exist in t_settings
        public const uint XONLINE_E_CONFIGDB_INVALID_PARENT                             = 0x80174005; // Caller specified an instance that is already a child and cannot be used as a parent instance.
        public const uint XONLINE_E_CONFIGDB_CANNOT_DEMOTE_PARENT                       = 0x80174006; // Parent instances cannot be demoted back into children.
        public const uint XONLINE_E_CONFIGDB_INVALID_INTERFACE                          = 0x80174007; // Caller specified an interface that does not exist in t_interfaces.
        public const uint XONLINE_E_CONFIGDB_NAME_TOO_LONG                              = 0x80174008; // Caller specified a named item (component, server, setting, etc.) whose name exceeeded the allowable limit.
        public const uint XONLINE_E_CONFIGDB_NO_PARAMETERS_SPECIFIED                    = 0x80174009; // Call specified no parameters where at least one is required.

        /// <summary>
        /// Catalog Watcher Events                                                      = 0x80175xxx
        /// </summary>
        public const uint XONLINE_E_CATALOGWATCHER_INVALID_ID                           = 0x80175000; // The ID does not exist in the database
        public const uint XONLINE_E_CATALOGWATCHER_PRODUCER_ERROR                       = 0x80175001; // Generic producer error
        public const uint XONLINE_E_CATALOGWATCHER_PUBLISHER_ERROR                      = 0x80175002; // Generic publisher error
        public const uint XONLINE_E_CATALOGWATCHER_WATCHER_ERROR                        = 0x80175003; // Generic Watcher error
        public const uint XONLINE_E_CATALOGWATCHER_ESPPUBLISHER_FAST_OPERATION_ERROR    = 0x80175004; // ESP operation error
        public const uint XONLINE_E_CATALOGWATCHER_ESPPUBLISHER_FAST_OPERATION_WARNING  = 0x80175005; // ESP operation warning
        public const uint XONLINE_E_CATALOGWATCHER_INVALID_DESTINATION_NAME             = 0x80175006; // The destination name is invalid
        public const uint XONLINE_E_CATALOGWATCHER_INVALID_RESOURCE_NAME                = 0x80175007; // The resource name is invalid
        public const uint XONLINE_E_CATALOGWATCHER_PRODUCER_INVALID_QUEUE_OPERATION     = 0x80175008; // The producer did not add anything to the queue
        public const uint XONLINE_E_CATALOGWATCHER_PUBLISHER_UPDATE_LSN_FAILED          = 0x80175009; // The publisher could not update the LSN
        public const uint XONLINE_E_CATALOGWATCHER_PUBLISHER_INVALID_QUEUE_OPERATION    = 0x8017500A; // The publisher did not dequeue
        public const uint XONLINE_E_CATALOGWATCHER_PUBLISHER_INCORRECT_LSN_ORDER        = 0x8017500B; // LSN's were not in monotonically increasing order
        public const uint XONLINE_E_CATALOGWATCHER_MEDIA_EXTRACTOR_MISSING_DOCUMENT     = 0x8017500C; // Missing Document
        public const uint XONLINE_E_CATALOGWATCHER_NULL_DOCUMENT_IN_QUEUE               = 0x8017500D; // Null document in queue
        public const uint XONLINE_E_CATALOGWATCHER_ZERO_QUEUE_SIZE                      = 0x8017500E; // Queue is being initialized with size 0
        public const uint XONLINE_E_CATALOGWATCHER_GENERATE_DOCUMENTS_INVALID_COUNT     = 0x8017500F; // Count of <= 0 passed to GenerateDocuments
        public const uint XONLINE_E_CATALOGWATCHER_PRODUCER_NOT_INITIALIZED_CORRECTLY   = 0x80175010; // Producer not initialized correctly
        public const uint XONLINE_E_CATALOGWATCHER_PUBLISHER_NEGATIVE_BUCKET            = 0x80175011; // Bucket identifier is negative
        public const uint XONLINE_E_CATALOGWATCHER_PUBLISHER_NULL_DOCUMENT              = 0x80175012; // Document is null
        public const uint XONLINE_E_CATALOGWATCHER_NULL_LSN                             = 0x80175013; // LSN is null
        public const uint XONLINE_E_CATALOGWATCHER_INVALID_INPUT_PARAMETER              = 0x80175014; // Invalid input parameter
        public const uint XONLINE_E_CATALOGWATCHER_MISSING_PARAMETER                    = 0x80175015; // Missing input parameter
        public const uint XONLINE_E_CATALOGWATCHER_COMMAND_FAILURE                      = 0x80175016; // Generic Command Failure
        public const uint XONLINE_E_CATALOGWATCHER_PRODUCER_INVALID_STATE               = 0x80175017; // Producer method has been invoked either without initializing or after an exception was thrown.
        public const uint XONLINE_E_CATALOGWATCHER_PRODUCER_NO_PDLC_CONFIG              = 0x80175018; // pdlc_mediatypes setting is absent in t_multisettings in npdb
        public const uint XONLINE_E_CATALOGWATCHER_PRODUCER_NO_RATEABLE_CONFIG          = 0x80175019; // ratings_mediatypes setting is absent in t_multisettings in npdb
        public const uint XONLINE_E_CATALOGWATCHER_PRODUCER_NOT_AN_INTEGER_SETTING      = 0x8017501A; // The setting is not an integer
        public const uint XONLINE_E_CATALOGWATCHER_PRODUCER_NO_EXEMPTGCFORTITLES        = 0x8017501B; // Missing exempt game content for titles multisetting
        public const uint XONLINE_E_CATALOGWATCHER_PRODUCER_NO_EXEMPTMEDIATYPES         = 0x8017501C; // Missing exempt media types multisetting
        public const uint XONLINE_E_CATALOGWATCHER_DOCUMENT_TOO_LARGE                   = 0x8017501D; // Document has been generated that is larger then FAST ESP can store
        public const uint XONLINE_E_CATALOGWATCHER_AZURESTORAGE_PUBLISHER_ERROR         = 0x8017501E; // AzureStorage Publisher Error
        public const uint XONLINE_E_CATALOGWATCHER_SPEECH_EXTRACTOR_MISSING_DOCUMENT    = 0x8017501F; // Missing Document

        ///<summary>
        ///Mix Common HResults                                                          = 0x80176xxx
        ///</summary>
        public const uint XONLINE_E_MIX_UNKNOWNERROR                                    = 0x80176000; // Unknown Error
        public const uint XONLINE_E_MIX_ENTITYFRAMEWORK_CONNECTION_ERROR                = 0x80176001; // SQL & Entity Framework Connection Error
        public const uint XONLINE_E_MIX_CONFIGUREPRODUCT                                = 0x80176002; // Configure Product Error
        public const uint XONLINE_E_MIX_GETPRODUCT                                      = 0x80176003; // Get Product Error
        public const uint XONLINE_E_MIX_CONFIGUREOFFER                                  = 0x80176004; // Configure Offer Error
        public const uint XONLINE_E_MIX_GETOFFER                                        = 0x80176005; // Get Offer Error
        public const uint XONLINE_E_MIX_WEBSGVALIDATIONERROR                            = 0x80176006; // WebSG Validation Error
        public const uint XONLINE_E_MIX_ARGUMENT_NULL                                   = 0x80176007; // Null input to mix
        public const uint XONLINE_E_MIX_ARGUMENT_NULL_INTERNAL                          = 0x80176008; // Null input within mix
        public const uint XONLINE_E_MIX_NOT_FOUND_IN_CATALOG                            = 0x80176009; // Item not found in catalog
        public const uint XONLINE_E_MIX_INVALID_MEDIA_RELATIONSHIP_TYPE                 = 0x8017600A; // MediaRelationShipType is invalid
        public const uint XONLINE_E_MIX_INVALID_OFFER_RELATIONSHIP_TYPE                 = 0x8017600B; // Offer relationship type is invalid
        public const uint XONLINE_E_MIX_NEW_MEDIA_FOR_EXISTING_OFFER                    = 0x8017600C; // New media id given for existing offer
        public const uint XONLINE_E_MIX_NEW_OFFER_FOR_EXISTING_OFFERINSTANCE            = 0x8017600D; // New offer id given for existing offer instance
        public const uint XONLINE_E_MIX_INVALID_DURATION_TYPE                           = 0x8017600E; // DurationType is Invalid
        public const uint XONLINE_E_MIX_INVALID_OFFER_RELATIONSHIP_MEDIA                = 0x8017600F; // related Medias are Invalid
        public const uint XONLINE_E_MIX_INVALID_OFFERTYPE_MEDIA                         = 0x80176010; // Offertype and MediaIds mismatch
        public const uint XONLINE_E_MIX_INVALID_TITLE_ID                                = 0x80176011; // Invalid Title ID Used
        public const uint XONLINE_E_MIX_INVALID_LEADERBOARD_ID                          = 0x80176012; // Invalid Leaderboard ID Used
        public const uint XONLINE_E_MIX_INVALID_XLAST                                   = 0x80176013; // Invalid Xlast Used
        public const uint XONLINE_E_MIX_DECOMPRESSION_ERROR                             = 0x80176014; // Decompression error when decompressing xlast
        public const uint XONLINE_E_MIX_INVALID_VERSION                                 = 0x80176015; // Invalid Version Used
        public const uint XONLINE_E_MIX_INVALID_PLATFORM                                = 0x80176016; // Invalid Platform Used
        public const uint XONLINE_E_MIX_INVALID_FILE_TYPE                               = 0x80176017; // Invalid File Type Used
        public const uint XONLINE_E_MIX_INVALID_GUID                                    = 0x80176018; // Empty GUID Used
        public const uint XONLINE_E_MIX_GAMEATTRIBUTE_INVALID_PROPERTY                  = 0x80176019; // Unknown game attribute property encountered
        public const uint XONLINE_E_MIX_GAMEATTRIBUTE_INVALID_PROPERTY_TYPE             = 0x8017601A; // Unknown game attribute property type encountered
        public const uint XONLINE_E_MIX_GAMEATTRIBUTE_INVALID_PROPERTY_VALUE            = 0x8017601B; // Unknown game attribute property value encountered
        public const uint XONLINE_E_MIX_MEDIALOCALEMAPS_INVALID_MAPPING                 = 0x8017601C; // Invalid mapping encountered processing MediaLocaleMaps
        public const uint XONLINE_E_MIX_INVALID_CONSUMABLE_QUANTITY                     = 0x8017601D; // Invalid quantity for game consumable offer
        public const uint XONLINE_E_MIX_FORBIDDEN_ENVIRONMENT                           = 0x8017601E; // Environment not allowed
        public const uint XONLINE_E_MIX_INVALID_MEDIATYPE                               = 0x8017601F; // Invalid MediaType used for a Product
        public const uint XONLINE_E_MIX_NEW_LIVEOFFERID_FOR_EXISTING_OFFER              = 0x80176020; // Attempt to change a live offer id mapping
        public const uint XONLINE_E_MIX_UNIQUE_RATINGSYSTEMS_ERROR                      = 0x80176021; // The rating list contains at least more than one instance from the same rating system
        public const uint XONLINE_E_MIX_PRODUCT_LOCALIZATION_NOT_FOUND                  = 0x80176022; // No localization text for this product is found the particular country for the offer instance
        public const uint XONLINE_E_MIX_CONCURRENCY_ERROR                               = 0x80176023; // Concurrency issue occured in Entity Framework
        public const uint XONLINE_E_MIX_INVALID_SERVICE_TYPE                            = 0x80176024; // invalid service type - xbox or zune
        public const uint XONLINE_E_MIX_INVALID_SUBSCRIPTION_TYPE                       = 0x80176025; // invalid subscription type - base, game, content
        public const uint XONLINE_E_MIX_INVALID_TIER                                    = 0x80176026; // invalid tier (0, 3, 6 ...)
        public const uint XONLINE_E_MIX_INVALID_SERVICE_PRIVILEGE_SET                   = 0x80176027; // invalid service privilege set (e.g. gold, silver, family, zune pass, phantasy star ...)
        public const uint XONLINE_E_MIX_CATALOG_CONSTRAINT_ERROR                        = 0x80176028; // Catalog SQL Constraint error occured
        public const uint XONLINE_E_MIX_ZERO_GUID_NOT_ALLOWED                           = 0x80176029; // The API does not support empty guids.
        public const uint XONLINE_E_MIX_GROUP_DOES_NOT_EXIST                            = 0x8017602A; // The group requested does not exist.
        public const uint XONLINE_E_MIX_INVALID_PRODUCTFAMILY                           = 0x8017602B; //product ->offerInstance mapping is happening even before service sets are defined
        public const uint XONLINE_E_MIX_INVALID_SKU_DELETE                              = 0x8017602C; // Invalid sku delete operation
        public const uint XONLINE_E_MIX_DUPLICATE_GROUP_NAME_NOT_ALLOWED                = 0x8017602D; // Group names must be unique
        public const uint XONLINE_E_MIX_INVALID_GROUP_NAME                              = 0x8017602E; // The group name is invalid.
        public const uint XONLINE_E_MIX_INVALID_GROUP_CREATOR                           = 0x8017602F; // The group creator is invalid.
        public const uint XONLINE_E_MIX_ARGUMENT_EMPTY                                  = 0x80176030; // Empty string passed into mix that needs to be filled in
        public const uint XONLINE_E_MIX_INVALID_CONFIG                                  = 0x80176031; // Invalid combination of configuration parameters.
        public const uint XONLINE_E_MIX_STATS_FORCE_REQUIRED                            = 0x80176032; // Leaderboard update needs force parameter to be successful
        public const uint XONLINE_E_MIX_MATCH_MISSING_REMOVE_MODE                       = 0x80176033; // MixMatch attemped to remove a mode with removeMode set to false
        public const uint XONLINE_E_MIX_MATCH_NEW_MODE_FOUND                            = 0x80176034; // MixMatch found a new mode added to the XLAST. This must be configured manually.
        public const uint XONLINE_E_MIX_MATCH_SQL_EXCEPTION                             = 0x80176035; // MixMatch encountered a SQL exception. This may be due to dropTable being set to false.
        public const uint XONLINE_E_MIX_GROUP_MUST_BE_EMPTY                             = 0x80176036; // The operation is not valid unless the group is empty.
        public const uint XONLINE_E_MIX_STRING_TOO_LONG                                 = 0x80176037; // A string parameter is too long
        public const uint XONLINE_E_MIX_MACHINE_NOT_IN_GROUP                            = 0x80176038; // The machine was not in the given group.
        public const uint XONLINE_E_MIX_CANNOT_MIGRATE_TO_SELF                          = 0x80176039; // Cannot migrate a group to itself.
        public const uint XONLINE_E_MIX_DUPLICATE_XRL_NOT_ALLOWED                       = 0x8017603A; // Duplicate title update location XRLs aren't allowed.
        public const uint XONLINE_E_MIX_FRONT_DOOR_RESET_ERROR                          = 0x8017603B; // Front Door Reset Error
        public const uint XONLINE_E_MIX_DUPLICATE_APP_NOT_ALLOWED                       = 0x8017603C; // Duplicate App Not Allowed
        public const uint XONLINE_E_MIX_ARRAY_TOO_LONG                                  = 0x80176040; // An array parameter is too long
        public const uint XONLINE_E_MIX_DUPLICATE_RANK_NOT_ALLOWED                      = 0x80176041; // Duplicate title update location ranks aren't allowed.
        public const uint XONLINE_E_MIX_OFFER_INVALID_SUBSCRIPTIONFAMILY_CONFIG         = 0x80176042; // Wrong LiveSubscriptionFamily Configuration
        public const uint XONLINE_E_MIX_OFFER_INVALID_SUBSCRIPTION_CONFIG               = 0x80176043; // Wrong LiveSubscription Configuration
        public const uint XONLINE_E_MIX_OFFER_NO_TIER_FOUND                             = 0x80176044; // No tier found
        public const uint XONLINE_E_MIX_OFFER_NO_FREQUENCY_FOUND                        = 0x80176045; // No Offer frequency found
        public const uint XONLINE_E_MIX_OFFER_ERROR_FAMILY_INGESTION                    = 0x80176046; //No family content ingestion supported
        public const uint XONLINE_E_MIX_OFFER_ERROR_LEGACY_OFFER                        = 0x80176047; //No Legacy offer mapping
        public const uint XONLINE_E_MIX_DUPLICATE_CONTENTID                             = 0x80176048; // A ContentId can only be associated with one MediaInstance/ProductPackage
        public const uint XONLINE_E_MIX_ERROR_INGESTING_MANIFEST                        = 0x80176049; // There was an error ingesting a new Etx manifest
        public const uint XONLINE_E_MIX_INVALID_VISIBILITY_STATUS                       = 0x80176050; // Invalid visibilitystatus (only allows 3,5 through mix)
        public const uint XONLINE_E_MIX_PRODUCT_DUPLICATE_IMAGE_INSTANCE_ID             = 0x80176051; // Duplicate Image Instance Id (ImageId, Lcid, SizeId, FormatId) not allowed through MIX
        public const uint XONLINE_E_MIX_OPERATION_NOT_SUPPORTED                         = 0x80176052; // Operation not supported or not yet implemented.
        public const uint XONLINE_E_MIX_PRODUCT_TOOMANYPUBLISHERBITCATEGORIES           = 0x80176053; // More than one Publisher Bit Category provided. Only 1 publisher bit is supported for in game browsing apis.
        public const uint XONLINE_E_MIX_NO_SETTING                                      = 0x80176054; // NPDB setting value is missing
        public const uint XONLINE_E_MIX_DUPLICATE_RATINGDESCRIPTOR                      = 0x80176056; // Duplicate RatingDescriptor provided
        public const uint XONLINE_E_MIX_PRODUCT_PUBLISHERBITCATEGORYMISSING             = 0x80176057; // Publisher Bit Category was not provided but is needed for this GameContent type
        public const uint XONLINE_E_MIX_BUSINESS_PARTNER_DOES_NOT_EXIST                 = 0x80176058; // STS Business Partner doesn't exist.
        public const uint XONLINE_E_MIX_TITLE_HAS_NO_BUSINESS_PARTNER                   = 0x80176059; // Setting a title's endpoints doesn't work when the title doesn't have a business partner.
        public const uint XONLINE_E_MIX_TITLE_TOO_MANY_ENDPOINTS                        = 0x8017605A; // Setting a title's endpoints doesn't work when the title doesn't have a business partner.
        public const uint XONLINE_E_MIX_APPLIES_TO_DOES_NOT_EXIST                       = 0x8017605B; // Setting a title's endpoint to an applies to that doesn't exist.
        public const uint XONLINE_E_MIX_UNSUPPORTED_TOKEN_TYPE                          = 0x8017605C; // Setting an applies to to an unsupported token type.
        public const uint XONLINE_E_MIX_UNSUPPORTED_ENDPOINT_PROTOCOL                   = 0x8017605D; // Invalid protocol for a title endpoint.
        public const uint XONLINE_E_MIX_INVALID_CLAIM_TYPE                              = 0x8017605E; // Invalid claim type.
        public const uint XONLINE_E_MIX_PRIVATE_CLAIM_TYPE                              = 0x8017605F; // Cannot use a private claim type in an applies to.
        public const uint XONLINE_E_MIX_PRODUCT_DUPLICATETERM                           = 0x80176060; // Duplicate Term in SearchInformation 
        public const uint XONLINE_E_MIX_PRODUCT_DUPLICATESEARCHLOCALE                   = 0x80176061; // Duplicate SearchInformation with the same Locale
        public const uint XONLINE_E_MIX_PRIVATE_BUSINESS_PARTNER                        = 0x80176062; // Cannot use mix APIs to modify a private Business Partner
        public const uint XONLINE_E_MIX_INVALID_HOSTNAME                                = 0x80176063; // hostname must not be an ip address
        public const uint XONLINE_E_MIX_HOSTNAME_IP_EXCLUSION                           = 0x80176064; // hostname and to/from ips are mutually exclusive
        public const uint XONLINE_E_MIX_INVALID_PORT                                    = 0x80176065; // port must be in range 0-65534 inclusive
        public const uint XONLINE_E_MIX_INVALID_IP_RANGE                                = 0x80176066; // invalid IP range, to is > from

        ///<summary>
        ///FML Common HResults                                                          = 0x80177xxx
        ///<summary>
        public const uint XONLINE_E_FML_UNKNOWN_ERROR                                   = 0x80177000; // Unknown Error
        public const uint XONLINE_E_FML_ALREADY_EXECUTING                               = 0x80177001; // Trying to start a new job while a job is currently executing.
        public const uint XONLINE_E_FML_ARGUMENT_NOT_FOUND                              = 0x80177002; // An argument was not found during the running of a job.
        public const uint XONLINE_E_FML_JOB_FAILED                                      = 0x80177003; // A job encountered an exception and was stopped.
        public const uint XONLINE_E_FML_OPERATION_FAILED                                = 0x80177004; // A job encountered an exception and was stopped.

        /// <summary>
        /// FAST ESP Engine Events                                                      = 0x80178xxx
        /// </summary>
        public const uint XONLINE_E_ESP_ENGINE_UNKNOWN_ERROR                            = 0x80178000; // Unknown error
        public const uint XONLINE_E_ESP_ENGINE_INVALID_PARAMETER                        = 0x80178001; // An invalid datatype was used
        public const uint XONLINE_E_ESP_ENGINE_INVALID_SYNTAX                           = 0x80178002; // Invalid syntax used for value type
        public const uint XONLINE_E_ESP_ENGINE_INVALID_DATA_TYPE                        = 0x80178003; // Invalid data type was used
        public const uint XONLINE_E_ESP_ENGINE_PARAMETER_NOT_FOUND                      = 0x80178004; // Could not find the parameter in the filter criteria
        public const uint XONLINE_E_ESP_ENGINE_INVALID_RULE                             = 0x80178005; // Rule could not be processed and had invalid data
        public const uint XONLINE_E_ESP_ENGINE_SEARCH_TERM_TO_LONG                      = 0x80178006; // Search term used is beyond the proper length allowed
        public const uint XONLINE_E_ESP_ENGINE_INVALID_PARAMETER_GROUPING               = 0x80178007; // An invalid grouping of parameters was used

        /// <summary>
        /// Marketplace Catalog Events                                                  = 0x80179xxx
        /// </summary>
        public const uint XONLINE_E_MARKETPLACECATALOG_UNKNOWN_ERROR                    = 0x80179000; // Unknown error
        public const uint XONLINE_E_MARKETPLACECATALOG_PARAMETER_MISSING                = 0x80179001; // A parameter is missing
        public const uint XONLINE_E_MARKETPLACECATALOG_BAD_FORMAT                       = 0x80179002; // A parameter is not formatted properly
        public const uint XONLINE_E_MARKETPLACECATALOG_DETAIL_LEVEL_MISSING             = 0x80179003; // A detail level is missing for a search hit

        //
        // XboxLive Token HRESULTS
        //
        public const uint XONLINE_E_XBOXLIVETOKEN_INVALID_VERSION                       = 0x80180000; // Token Major or Minor version number invalid
        public const uint XONLINE_E_XBOXLIVETOKEN_INVALID_ISSUER                        = 0x80180001; // Token Issuer invalid
        public const uint XONLINE_E_XBOXLIVETOKEN_INVALID_STATEMENT_COUNT               = 0x80180002; // Token contains an unexpected number of statements
        public const uint XONLINE_E_XBOXLIVETOKEN_INVALID_STATEMENT_TYPE                = 0x80180003; // Token statement is not of the expected type
        public const uint XONLINE_E_XBOXLIVETOKEN_INVALID_THUMBPRINT                    = 0x80180004; // Token not signed by expected certificate
        public const uint XONLINE_E_XBOXLIVETOKEN_INVALID_CLIENTTHUMBPRINT              = 0x80180005; // Token not being used with the certificate for which it was issued
        public const uint XONLINE_E_XBOXLIVETOKEN_INVALID_PLATFORMTYPE                  = 0x80180006; // Platform type not valid or inconsistent with token claims

        public const uint XONLINE_E_XBOXLIVETOKEN_CERT_CONFIG                           = 0x80180020; // Configuration problem caused GetCertificate failure

        //
        // Active Auth HRESULTS
        //
        public const uint XONLINE_E_AAINFO_TOKEN_DATA_NOTFOUND                          = 0x80180101; // AA Token Data not found
        public const uint XONLINE_E_AAINFO_TOKEN_FIELD_NOTVALID                         = 0x80180102; // AA Token field not valid with Token

        public const uint XONLINE_E_AUTHSG_TRANSFERENCODING_HEADER_NOTVALID             = 0x80180201; // Transfer-Encoding header MUST include chunked

        //DO NOT ADD EVENTS IN 0x80190000 to 0x8019FFFF.These are new ctp error codes


        //
        // XClaimProvider HRESULTS                                                      = 0x801A05xx
        //
        public const uint XONLINE_E_XCLAIMPROVIDER_NOXUIDCLAIM                          = 0x801A0500; // A Xuid Claim is not present, user specific claim types are not possible
        public const uint XONLINE_E_XCLAIMPROVIDER_DELEGATIONTOKEN_INVALID              = 0x801A0501; // Invalid Delegation Token
        public const uint XONLINE_E_XCLAIMPROVIDER_DELEGATIONTOKEN_VERSION_INVALID      = 0x801A0502; // Invalid Delegation Token version
        public const uint XONLINE_E_XCLAIMPROVIDER_XUIDCLAIM_INVALID                    = 0x801A0503; // Invalid Xuid claim
        public const uint XONLINE_E_XCLAIMPROVIDER_PUIDCLAIM_INVALID                    = 0x801A0504; // Invalid Puid claim
        public const uint XONLINE_E_XCLAIMPROVIDER_GETUSER_FAILURE                      = 0x801A0505; // Error calling Uodb (p_xuser_user_get)

        /// <summary>
        /// Zune DB Catalog Watcher Events                                           = 0x801A1xxx
        /// </summary>
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_INVALID_ID                           = 0x801A1000; // The ID does not exist in the database
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PRODUCER_ERROR                       = 0x801A1001; // Generic producer error
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PUBLISHER_ERROR                      = 0x801A1002; // Generic publisher error
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_WATCHER_ERROR                        = 0x801A1003; // Generic Watcher error
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_ESPPUBLISHER_FAST_OPERATION_ERROR    = 0x801A1004; // ESP operation error
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_ESPPUBLISHER_FAST_OPERATION_WARNING  = 0x801A1005; // ESP operation warning
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_INVALID_DESTINATION_NAME             = 0x801A1006; // The destination name is invalid
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_INVALID_RESOURCE_NAME                = 0x801A1007; // The resource name is invalid
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PRODUCER_INVALID_QUEUE_OPERATION     = 0x801A1008; // The producer did not add anything to the queue
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PUBLISHER_UPDATE_LSN_FAILED          = 0x801A1009; // The publisher could not update the LSN
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PUBLISHER_INVALID_QUEUE_OPERATION    = 0x801A100A; // The publisher did not dequeue
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_ESPPUBLISHER_INCORRECT_LSN_ORDER     = 0x801A100B; // LSN's were not in monotonically increasing order
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_MEDIA_EXTRACTOR_MISSING_DOCUMENT     = 0x801A100C; // Missing Document
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_NULL_DOCUMENT_IN_QUEUE               = 0x801A100D; // Null document in queue
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_ZERO_QUEUE_SIZE                      = 0x801A100E; // Queue is being initialized with size 0
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_GENERATE_DOCUMENTS_INVALID_COUNT     = 0x801A100F; // Count of <= 0 passed to GenerateDocuments
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PRODUCER_NOT_INITIALIZED_CORRECTLY   = 0x801A1010; // Producer not initialized correctly
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PUBLISHER_NEGATIVE_BUCKET            = 0x801A1011; // Bucket identifier is negative
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PUBLISHER_NULL_DOCUMENT              = 0x801A1012; // Document is null
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_NULL_LSN                             = 0x801A1013; // LSN is null
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_INVALID_INPUT_PARAMETER              = 0x801A1014; // Invalid input parameter
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_MISSING_PARAMETER                    = 0x801A1015; // Missing input parameter
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_COMMAND_FAILURE                      = 0x801A1016; // Generic Command Failure
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PRODUCER_INVALID_STATE               = 0x801A1017; // Producer method has been invoked either without initializing or after an exception was thrown.
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PRODUCER_NO_PDLC_CONFIG              = 0x801A1018; // pdlc_mediatypes setting is absent in t_multisettings in npdb
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PRODUCER_NO_RATEABLE_CONFIG          = 0x801A1019; // ratings_mediatypes setting is absent in t_multisettings in npdb
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PRODUCER_NOT_AN_INTEGER_SETTING      = 0x801A101A; // The setting is not an integer
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_PRODUCER_OPERATION_ERROR             = 0x801A101B; // producer operation error
        public const uint XONLINE_E_ZUNEDB_CATALOGWATCHER_DOCUMENT_TOO_LARGE                   = 0x801A101D; // Document has been generated that is larger then FAST ESP can store

        // implementation to make this behave like a value type

        private uint _value;


        private HResult(uint value)
        {
            _value = value;
        }


        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }


        public override string ToString()
        {
            // the one way to display an HResult
            return "0x" + _value.ToString("X08");
        }


        public bool HasName
        {
            get { return _nameMap.ContainsKey(_value); }
        }

        public string Name
        {
            get
            {
                string s = null;
                if (!_nameMap.TryGetValue(_value, out s))
                {
                    s = ToString();
                }
                return s;
            }
        }

        public static implicit operator HResult(uint value)
        {
            return  new HResult(value);
        }

        public static implicit operator uint(HResult hResult)
        {
            // convert a HResult to uint
            return hResult._value;
        }

        #region IEquatable<HResult> Members


        public bool Equals(HResult other)
        {
            return _value == other._value;
        }

        #endregion

        public static HResult Parse(string s)
        {
            if (s.StartsWith("0x", true, CultureInfo.CurrentCulture)) s = s.Substring(2);
            return new HResult(Convert.ToUInt32(s, 16));
        }


        public static bool TryParse(string s, out HResult hr)
        {
            try
            {
                hr = HResult.Parse(s);
                return true;
            }
            catch
            {
                hr = new HResult(0);
                return false;
            }
        }

        #region IXmlSerializable Members

        public void ReadXml(XmlReader reader)
        {
            _value = (uint) XmlConvert.ToUInt32(reader.ReadElementContentAsString());
        }

        public void WriteXml(XmlWriter writer)
        {
            writer.WriteValue(_value.ToString());
        }

        public XmlSchema GetSchema()
        {
            return (null);
        }

        #endregion

        public static XmlQualifiedName HResultSchema(XmlSchemaSet xs)
        {
            return new XmlQualifiedName("unsignedInt", XmlSchema.Namespace);
        }

        public bool IsFailure()
        {
            return (_value >> 31 == 1);
        }

        public bool IsSuccess()
        {
            return (_value >> 31 == 0);
        }

        public bool IsOk()
        {
            return (_value == HResult.S_OK);
        }

        public static bool Failed(HResult hr)
        {
            return hr.IsFailure();
        }

        public static bool Succeeded(HResult hr)
        {
            return hr.IsSuccess();
        }

        static Dictionary<uint, string> _nameMap;

        static object lockObject = new object();
        static internal void AddConstsAsHResults(Type t, Func<object, uint> selector)
        {
            lock (lockObject)
            {
                var newDict = new Dictionary<uint, string>(_nameMap);

                var enums = from f in t.GetFields(BindingFlags.Static | BindingFlags.DeclaredOnly | BindingFlags.Public)
                            where f.IsLiteral
                            let key = selector(f.GetValue(null))
                            where !newDict.ContainsKey(key)
                            select new KeyValuePair<uint, string>(key, f.Name);

                foreach (var e in enums)
                {
                    newDict[e.Key] = e.Value;
                }

                _nameMap = newDict;
            }
        }

        static HResult()
        {
            _nameMap = new Dictionary<uint, string>();

            try
            {
                AddConstsAsHResults(typeof(HResult), o => (uint)o);
            }
            catch (Exception)
            {
                // Nothing really to do, dictionary will just be empty
            }
        }
    }
}

