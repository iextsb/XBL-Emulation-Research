using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Reflection;

namespace STF.common.service
{
    [ComVisible(false)]
    public class XOn
    {


        public const uint UTF8_MULT = 3;

        // Since most dateimes on the server are FILETIMEs on the
        // client, the miniumus are different and one causes
        // an overflow of the other.   So use this instead.
        // (look familiar?)
        public static DateTime MinDateTime = new DateTime(2002, 11, 15);



        //
        // special title ids
        //

        public const uint WEB_TITLE_ID               = 0xFFED0000;
        public const uint DASH_TITLE_ID              = 0xFFFE0000;
        public const uint XENON_DASH_TITLE_ID        = 0xFFFE07D1;
        public const uint XENON_LIVE_SIGNUP_TITLE_ID = 0xFFFE07DE;
        public const uint FUSION_TITLE_ID            = 0xFFFE07D2;
        public const uint XENON_LAUNCHER_TITLE_ID    = 0xFFFE07FF;
        public const uint TITLE_FAMILY_MASK          = 0xffff0000;
        public const uint XARCADE_TITLE_FAMILY       = 0x58410000;
        public const uint X_CUSTOM_PICTURE_TITLEID   = 0xFFFE0700;
        public const uint X_AVATAR_PICTURE_TITLEID   = 0xFFFE0854;
        public const uint PC_DASH_TITLE_ID           = 0x585207d1;
        public const uint MOBILE_TITLE_ID            = 0x4D5308EC;

        // this is the title id used by crux for music subscriptions, wcmusic security checks,
        // and crux video offers modeled in t_offers
        public const uint CRUX_TITLE_ID              = 0xFFFE0777;
        public const uint ZUNE_TITLE_ID              = 0xFFFD0000;

        //
        // general globals
        //
        public const uint MAX_TITLE_NAME_LEN                       = 255;
        public const uint XONLINE_MAX_LOGON_USERS                  = 4;
        public const uint XONLINE_MAX_ALTERNATE_TITLE_ID           = 4;
        public const uint XONLINE_MAX_DWORD_SERVICEIDS             = 4;
        public const uint XONLINE_GAMERTAG_SIZE                    = 16;
        public const uint MAX_TEAM_NAME_SIZE                       = 16;
        public const uint XONLINE_MAX_CONSOLE_SERIAL_NUMBER_LENGTH = 12;

        //
        // offer types
        //
        public const uint XONLINE_OFFERING_SUBSCRIPTION = 1;
        public const uint XONLINE_OFFERING_CONTENT      = 2;
        public const uint XONLINE_OFFERING_RENEWAL      = 4;

        //
        //  Ticket flags
        //

        public const uint XONLINE_USER_VOICE_NOT_ALLOWED    = 0x00010000;
        public const uint XONLINE_USER_PURCHASE_NOT_ALLOWED = 0x00020000;
        public const uint XONLINE_USER_NICKNAME_NOT_ALLOWED = 0x00040000;

        //
        // Parental control groups
        //
        public const int PARENTAL_CONTROL_GROUP_OPEN       = 0;
        public const int PARENTAL_CONTROL_GROUP_MEDIUM     = 1;
        public const int PARENTAL_CONTROL_GROUP_RESTRICTED = 2;


        // privilege bits
        ///////////////////////////////////////////////////////////////////////

        public const int XONLINE_MAX_PRIVILEGE_ID              = 256;
        public const int XONLINE_NUM_PRIVILEGE_DWORDS          = 8;
        public const int XONLINE_NUM_BASE_SERVICES_DWORDS      = 4;
        public const int XONLINE_NUM_MACHINE_PRIVILEGES_DWORDS = 1;
        public const int XONLINE_NUM_COMMON_PRIVILEGES_DWORDS  = 5; // Sum of machine privileges + base privileges
        public const int XONLINE_NUM_USER_PRIVILEGES_DWORDS    = 3;

        // machine privileges
        ///////////////////////////////////////////////////////////////////////

        public const int MPRIVILEGE_MIN                   = 128;
        public const int MPRIVILEGE_XONWATCH              = 128;
        public const int MPRIVILEGE_EDITORIAL             = 129;
        public const int MPRIVILEGE_NULL_ENCRYPTION       = 130;
        public const int MPRIVILEGE_CHALLENGE_BYPASS      = 131;
        public const int MPRIVILEGE_GEOFENCE_EXEMPT       = 132;
        public const int MPRIVILEGE_NETWORK_AUTH_LIST     = 133;
        public const int MPRIVILEGE_MAX                   = 160;

        // user privilege bits
        ///////////////////////////////////////////////////////////////////////

        public const int XPRIVILEGE_MAX = 255;
        public const int XPRIVILEGE_MIN = 209;

        // Add Friends
        public const byte XPRIVILEGE_ADD_FRIEND                                 = 255;

        // Sessions
        public const byte XPRIVILEGE_MULTIPLAYER_SESSIONS                       = 254;
        public const byte XPRIVILEGE_MULTIPLAYER_ENABLED_BY_TIER                = 253;

        // Communications
        public const byte XPRIVILEGE_COMMUNICATIONS                             = 252;
        public const byte XPRIVILEGE_COMMUNICATIONS_FRIENDS_ONLY                = 251;

        // sending video messages is restricted by tier and needs a second bit
        public const byte XPRIVILEGE_VIDEO_MESSAGING_SEND                       = 250;

        // Profile
        public const byte XPRIVILEGE_PROFILE_VIEWING                            = 249;
        public const byte XPRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY               = 248;

        // Viewing of User Created Content
        public const byte XPRIVILEGE_USER_CREATED_CONTENT                       = 247;
        public const byte XPRIVILEGE_USER_CREATED_CONTENT_FRIENDS_ONLY          = 246;

        // Premium Content Purchases
        public const byte XPRIVILEGE_PURCHASE_CONTENT                           = 245;

        // Presence
        public const byte XPRIVILEGE_PRESENCE                                   = 244;
        public const byte XPRIVILEGE_PRESENCE_FRIENDS_ONLY                      = 243;

        // Xbox1 Live Access
        public const byte XPRIVILEGE_XBOX1_LIVE_ACCESS                          = 242;

        // Cross platform gameplay (PCs <-> Consoles)
        public const byte XPRIVILEGE_CROSS_PLATFORM_MULTIPLAYER                 = 241;

        // Cross platform system communication (PCs <-> Consoles)
        public const byte XPRIVILEGE_CROSS_PLATFORM_SYSTEM_COMMUNICATION        = 240;

        // Only users on consoles flagged for selective updates will have this
        public const byte XPRIVILEGE_PREVIOUS_LIVE_PROTOCOLS                    = 239;

        // Player-to-player trading
        public const byte XPRIVILEGE_TRADE_CONTENT                              = 238;

        // Argo explicit content
        public const byte XPRIVILEGE_MUSIC_EXPLICIT_CONTENT                     = 237;

        // Ability to test beta Live features
        public const byte XPRIVILEGE_TESTER_ACCESS                              = 236; // on (allow) | off (disallow)

        // Video Communications
        public const byte XPRIVILEGE_VIDEO_COMMUNICATIONS                       = 235;
        public const byte XPRIVILEGE_VIDEO_COMMUNICATIONS_FRIENDS_ONLY          = 234;

        // Discoverability - let XBL-Friends send me a WL-Buddy request
        public const byte XPRIVILEGE_SHARE_WLID_WITH_FRIENDS                    = 233; // on (allow) | off (disallow)

        // Discoverability - let WL-Buddies send me an XBL-Friend request
        public const byte XPRIVILEGE_SHARE_GAMERTAG_WITH_BUDDIES                = 232; // on (allow) | off (disallow)

        public const byte XPRIVILEGE_METRO_ACCESS                               = 231; // on (allow) | off (disallow)

        public const byte XPRIVILEGE_SHARE_FRIENDS_LIST                         = 230; // on (allow) | off (disallow)
        public const byte XPRIVILEGE_SHARE_FRIENDS_LIST_FRIENDS_ONLY            = 229; // on (allow) | off (disallow)

        // Allow passport switching
        public const byte XPRIVILEGE_PASSPORT_SWITCHING                         = 228; // on (allow) | off (disallow)

        // Allow user to manage their payment instruments
        public const byte XPRIVILEGE_BILLING_SWITCHING                          = 227; // on (allow) | off (disallow)

        // Use of dedicated servers for multiplayer games (mainly PCs)
        public const byte XPRIVILEGE_MULTIPLAYER_DEDICATED_SERVER               = 226; // on (allow) | off (disallow)

        // user has a child account and is eligible to graduate
        public const byte XPRIVILEGE_USER_GRADUATION                            = 225; // on (allow) | off (disallow)

        // access to Netflix app
        public const byte XPRIVILEGE_PREMIUM_VIDEO                              = 224; // on (allow) | off (disallow)

        // access to Xbox Live Primetime (Server-Backed Games)
        public const byte XPRIVILEGE_PRIMETIME                                  = 223; // on (allow) | off (disallow)

        // user can publish content to their console
        public const byte XPRIVILEGE_CONTENT_AUTHOR                             = 222; // on (allow) | off (disallow)

        // user can query user PII
        public const byte XPRIVILEGE_PII_ACCESS                                 = 221; // on (allow) | off (disallow)

        // user can change their social network discoverability
        public const byte XPRIVILEGE_SOCIAL_NETWORK_SHARING                     = 220; // on (allow) | off (disallow)

        // user has subscription title privilege
        public const byte XPRIVILEGE_SUBSCRIPTION_TITLE                         = 219; // true | false

        // user has subscription content privilege   
        public const byte XPRIVILEGE_SUBSCRIPTION_CONTENT                       = 218; // true | false

        // purchase privilege can be onbtained with pin
        public const byte XPRIVILEGE_PURCHASE_CONTENT_REQUIRES_PIN              = 217; // true | false

        // passport switching can be obtained with pin
        public const byte XPRIVILEGE_PASSPORT_SWITCHING_REQUIRES_PIN            = 216; // true | false

        // billing switching can be obtain with pin
        public const byte XPRIVILEGE_BILLING_SWITCHING_REQUIRES_PIN             = 215; // true | false

        // user is entitled to premium content
        public const byte XPRIVILEGE_PREMIUM_CONTENT                            = 214; // true | false

        // user is entitled to family subscription functionality (family center)
        public const byte XPRIVILEGE_FAMILY                                     = 213; // true | false

        // unsafe or family programming for the user.
        public const byte XPRIVILEGE_UNSAFE_PROGRAMMING                         = 212; // on (regular programming) | off (family programming)

        // user is allowed to upload content to external providers
        public const byte XPRIVILEGE_SHARE_CONTENT                              = 211; // on (allow) | off (disallow)

        // used by customer support personnel to override default behaviour
        public const byte XPRIVILEGE_SUPPORT_OVERRIDE                           = 210; // on (allow) | off (disallow)

        // user is allowed to save games in cloud storage
        public const byte XPRIVILEGE_CLOUD_SAVED_GAMES                          = 209; // on (allow) | off (disallow)

        //
        //  User status flags
        //

        public const uint XONLINE_USER_STATUS_ACTIVE            = ((ushort)0x0001);
        public const uint XONLINE_USER_STATUS_LOCKED_OUT        = ((ushort)0x0002);
        public const uint XONLINE_USER_STATUS_MUST_CHANGE_NAME  = ((ushort)0x0004);

        //
        // User Machine Trust Level
        // 
        public const int  XONLINE_USER_MACHINE_TRUST_LEVEL_UNKNOWN_MACHINE = -2;
        public const int  XONLINE_USER_MACHINE_TRUST_LEVEL_UNKNOWN         = -1;
        public const int  XONLINE_USER_MACHINE_TRUST_LEVEL_NOT_TRUSTED     = 0;
        public const int  XONLINE_USER_MACHINE_TRUST_LEVEL_TRUSTED         = 1;

        //
        // Presence
        //

        public const uint XONLINE_MAX_FRIEND_COUNT        = 100;


        //
        // Supported Dash languages
        //

        public const uint XONLINE_LANGUAGE_MIN = 1;
        public const uint XONLINE_LANGUAGE_MAX = 12;

        //
        // XONLINEP_USER fields
        //

        public const uint XONLINE_NAME_SIZE               = 16;
        public const uint XONLINE_NAME_MAX_SIZE           = 15;
        public const uint XONLINE_KINGDOM_SIZE            = 12;
        public const uint XONLINE_KINGDOM_MAX_SIZE        = 11;
        public const uint XONLINE_PIN_LENGTH              = 4;
        public const uint XONLINE_MAX_STORED_ONLINE_USERS = 8;
        public const uint XONLINE_USER_SIGNATURE_LENGTH   = 8;
        public const uint XONLINE_USERDOMAIN_SIZE         = 20;
        public const uint XONLINE_REALM_NAME_SIZE         = 24;
        public const uint XONLINE_KEY_LENGTH              = 16;

        public const uint XONLINE_NICKNAME_MAX_SIZE       = 63;

        public const string XONLINE_REALM_NAME            = "PASSPORT.NET";


        //
        // USER_ACCOUNT_INFO fields
        //
        public const int MAX_FIRSTNAME_SIZE              = 64;
        public const int MAX_LASTNAME_SIZE               = 64;
        public const int MAX_EMAIL_SIZE                  = 129;
        public const int MAX_PHONE_PREFIX_SIZE           = 12;
        public const int MAX_PHONE_NUMBER_SIZE           = 12;
        public const int MAX_PHONE_EXTENSION_SIZE        = 12;
        public const int MAX_STREET_SIZE                 = 128;
        public const int MAX_CITY_SIZE                   = 64;
        public const int MAX_DISTRICT_SIZE               = 64;
        public const int MAX_STATE_SIZE                  = 64;
        public const int MAX_COUNTRYCODE_SIZE            = 2;
        public const int MAX_POSTALCODE_SIZE             = 16;
        public const int MAX_CC_NAME_SIZE                = 64;
        public const int MAX_CC_TYPE_SIZE                = 32;
        public const int MAX_CC_NUMBER_SIZE              = 24;
        public const int MAX_CC_EXPIRATION_SIZE          = 6;
        public const int MAX_BANK_CODE_SIZE              = 64;
        public const int MAX_BRANCH_CODE_SIZE            = 64;
        public const int MAX_CHECK_DIGITS_SIZE           = 64;

        public const int PRIVILEGE_DWORD_LENGTH          = 8;
        public const int ACCOUNT_PIN_LENGTH              = 4;
        public const int ACTIVATION_CODE_LENGTH          = 25;

        //
        // Number of XC_LANGUAGE_ defines in xbox.h (eg XC_LANGUAGE_ENGLISH).
        // Also the number of v1LanguageId members.
        //
        public const uint MAX_DASH_LANG_ID = 12;

        //
        // Passport
        //
        public const int XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN           = 113;
        public const int XONLINE_PASSPORT_PASSWORD_MAX_LEN              = 32;
        public const int XONLINE_PASSPORT_SECRET_QUESTION_MIN_LEN       = 5;
        public const int XONLINE_PASSPORT_SECRET_QUESTION_MAX_LEN       = 64;
        public const int XONLINE_PASSPORT_SECRET_ANSWER_MIN_LEN         = 5;
        public const int XONLINE_PASSPORT_SECRET_ANSWER_MAX_LEN         = 64;
        public const int XONLINE_PASSPORT_LOGIN_TOKEN_REQUEST_MAX_LEN   = 2000;
        public const int XONLINE_PASSPORT_PUBLIC_KEY_MODULUS_MAX_LEN    = 128;
        public const int XONLINE_PASSPORT_SESSION_TOKEN_LEN             = 28;
        public const int XONLINE_PASSPORT_ENCRYPTED_PASSWORD_MAX_LEN    = 384;
        public const int XONLINE_PASSPORT_ENCRYPTED_SESSION_KEY_MAX_LEN = 128;
        public const int XONLINE_PASSPORT_PUBLIC_KEY_DIGEST_LEN         = 20;
        public const int XONLINE_PASSPORT_SECRET_QUESTION_MAX_COUNT     = 10;
        public const int XONLINE_PASSPORT_LOGIN_NONCE_MIN_LEN           = 32;
        public const int XONLINE_PASSPORT_LOGIN_NONCE_MAX_LEN           = 32;
        public const int XONLINE_PASSPORT_LOGIN_CIPHER_VALUE_MAX_LEN    = 8192;
        public const int XONLINE_PASSPORT_LOGIN_SERVICE_ID_MIN          = 0;
        public const int XONLINE_PASSPORT_LOGIN_LEGACY_SERVICE_ID       = 0;
        public const int XONLINE_PASSPORT_LOGIN_XBOXLIVE_SERVICE_ID     = 1;
        public const int XONLINE_PASSPORT_LOGIN_MESSENGER_SERVICE_ID    = 2;
        public const int XONLINE_PASSPORT_LOGIN_SERVICE_ID_MAX          = 2;
        public const ulong XONLINE_PASSPORT_INVALID_ID                  = 0xFFFFFFFFFFFFFFFF;

        //
        // Content
        //
        public const uint XONLINE_CONTENT_ID_LEN              = 20;
        public const uint XONLINE_CONTENT_SYMMETRIC_KEY_LEN   = 16;
        public const uint XONLINE_CONTENT_PUBLIC_KEY_LEN      = 284;
        public const uint XONLINE_CONTENT_XRL_MAX_LEN         = 256;
        public const uint XONLINE_CONTENT_LOCATIONS_MAX_COUNT = 10;
        public const uint XONLINE_CONTENT_LICENSE_MAX_LEN     = 2048;

        //
        // Diet Orange
        //
        public const uint REVOCATION_LIST_CLIENT_NONCE_SIZE   = 16;
        public const uint REVOCATION_LIST_SIGNATURE_SIZE      = 256;
        public const uint REVOCATION_LIST_SERVER_NONCE_SIZE   = 16;
        public const uint REVOCATION_LIST_MAX_ENTRIES         = 400;
        public const uint REVOCATION_LIST_ENTRY_DIGEST_SIZE   = 20;

        //
        // Title activation (China)
        //
        public const uint TITLE_ACTIVATION_LIST_SIGNATURE_SIZE = 256;
        public const uint TITLE_ACTIVATION_LIST_MAX_LEN        = 200; // arbitrary

        //
        // Storage
        //
        public const int  MAX_STORAGE_PATHNAME_LENGTH        = 255;
        public const int  MAX_STORAGE_PATHNAME_DOMAIN_LENGTH = 63;

        //
        // Query
        //
        public const int XONLINE_QUERY_MAX_STRING_ATTRIBUTE_LEN = 400;
        public const int XONLINE_QUERY_MAX_BLOB_ATTRIBUTE_LEN   = 800;
        public const int XONLINE_QUERY_MAX_PAGE                 = 255;
        public const int XONLINE_QUERY_MAX_PAGE_SIZE            = 1024;
        public const int XONLINE_QUERY_MAX_SPECS                = 255;
        public const int XONLINE_QUERY_MAX_ATTRIBUTES           = 255;


        public const int X_ATTRIBUTE_DATATYPE_MASK              = 0x00F00000;
        public const int X_ATTRIBUTE_DATATYPE_INTEGER           = 0x00000000;
        public const int X_ATTRIBUTE_DATATYPE_STRING            = 0x00100000;
        public const int X_ATTRIBUTE_DATATYPE_BLOB              = 0x00200000;
        public const int X_ATTRIBUTE_DATATYPE_NULL              = 0x00F00000;

        public const int X_ATTRIBUTE_DATAFLAG_MASK              = 0x07000000;
        public const int X_ATTRIBUTE_DATAFLAG_MAPPED            = 0x01000000;
        public const int X_ATTRIBUTE_DATAFLAG_PARAM             = 0x02000000;
        public const int X_ATTRIBUTE_DATAFLAG_CONSTANT          = 0x04000000;

        public const uint XONLINE_TITLELOG_ATTR_DATE            = 0x8000000a;
        public const uint XONLINE_TITLELOG_ATTR_SERVICE         = 0x8000000b;
        public const uint XONLINE_TITLELOG_ATTR_SEVERITY        = 0x8000000c;
        public const uint XONLINE_TITLELOG_ATTR_MESSAGE         = 0x8010000d;
        public const uint XONLINE_TITLELOG_DATASET_ID           = 0xffff;

        //
        // Cron
        //
        public const int XONLINE_CRON_MIN_INTERVAL_SECS         = 60;

        //
        // event IDs - MUST MATCH VALUES IN xeventids.h
        //
        public const uint XeventStatusInfo                    = 0x40000001;
        public const uint XeventCodeError                     = 0xC0000002;
        public const uint XeventConfigError                   = 0xC0000003;
        public const uint XeventConfigWarning                 = 0x80000004;
        public const uint XeventCommFailedError               = 0xC0000005;
        public const uint XeventCommUnexpectedError           = 0xC0000006;
        public const uint XeventHackWarning                   = 0x80000007;
        public const uint XeventGameError                     = 0xC0000008;
        public const uint XeventPartnerError                  = 0xC0000009;


        //
        // protocol version number - MUST MATCH VALUES IN STF.x !!!
        //
        public const uint XONLINE_MATCHMAKING_SERVICE_VER         = 0x00010000;
        public const uint XONLINE_STATISTICS_SERVICE_VER          = 0x00010000;
        public const uint XONLINE_FEEDBACK_SERVICE_VER            = 0x00010000;
        public const uint XONLINE_BILLING_OFFERING_SERVICE_VER    = 0x00010000;
        public const uint XONLINE_PRESENCE_SERVICE_VER            = 0x00010000;
        public const uint XONLINE_MESSAGE_SERVICE_VER             = 0x00010000;
        public const uint XONLINE_AUTO_UPDATE_SERVICE_VER         = 0x00010000;
        public const uint XONLINE_BASE_SUBSCRIPTION_SERVICE_VER   = 0x00010000;
        public const uint XONLINE_USER_ACCOUNT_SERVICE_VER        = 0x00010000;

        public static uint ParseMajorVersion(uint uiversion)
        {
            return (uiversion >> 16);
        }

        public static uint ParseMinorVersion(uint uiversion)
        {
            return (uiversion & 0x0000ffff);
        }

        //
        // message types - required or recommended
        //
        public const uint XONLINE_MSGTYPE_RECOMMENDED       = 0;
        public const uint XONLINE_MSGTYPE_REQUIRED          = 1;

        //
        // message ids - these correspond to messages that can be put into a users message queue
        //
        public const uint XONLINE_MSGID_VOICEBAN_1_DAY      = 1;
        public const uint XONLINE_MSGID_VOICEBAN_1_WEEK     = 2;
        public const uint XONLINE_MSGID_VOICEBAN_2_WEEKS    = 3;
        public const uint XONLINE_MSGID_VOICEBAN_PERMANENT  = 4;
        public const uint XONLINE_MSGID_GAMECLIP_REMOVED    = 5;
        public const uint XONLINE_MSGID_RENEWAL             = 6;

        // key in httpcontext used to track error performance counters
        public const string ERROR_PERF_COUNTERS = "ErrorPerformanceCounters";
        public const string SOAP_ERROR_PERF_COUNTERS = "SoapErrorPerfCtrs";

        // From xbox.x, used by the String server and Messaging widget
        public const ushort XC_LANGUAGE_UNKNOWN             = 0;
        public const ushort XC_LANGUAGE_ENGLISH             = 1;
        public const ushort XC_LANGUAGE_JAPANESE            = 2;
        public const ushort XC_LANGUAGE_GERMAN              = 3;
        public const ushort XC_LANGUAGE_FRENCH              = 4;
        public const ushort XC_LANGUAGE_SPANISH             = 5;
        public const ushort XC_LANGUAGE_ITALIAN             = 6;
        public const ushort XC_LANGUAGE_KOREAN              = 7;
        public const ushort XC_LANGUAGE_TCHINESE            = 8;
        public const ushort XC_LANGUAGE_PORTUGUESE          = 9;
        public const ushort XC_LANGUAGE_SCHINESE            = 10;
        public const ushort XC_LANGUAGE_POLISH              = 11;
        public const ushort XC_LANGUAGE_RUSSIAN             = 12;

        //
        // Country Codes
        //
        public const uint XONLINE_COUNTRY_UNITED_ARAB_EMIRATES = 1;
        public const uint XONLINE_COUNTRY_ALBANIA              = 2;
        public const uint XONLINE_COUNTRY_ARMENIA              = 3;
        public const uint XONLINE_COUNTRY_ARGENTINA            = 4;
        public const uint XONLINE_COUNTRY_AUSTRIA              = 5;
        public const uint XONLINE_COUNTRY_AUSTRALIA            = 6;
        public const uint XONLINE_COUNTRY_AZERBAIJAN           = 7;
        public const uint XONLINE_COUNTRY_BELGIUM              = 8;
        public const uint XONLINE_COUNTRY_BULGARIA             = 9;
        public const uint XONLINE_COUNTRY_BAHRAIN              = 10;
        public const uint XONLINE_COUNTRY_BRUNEI_DARUSSALAM    = 11;
        public const uint XONLINE_COUNTRY_BOLIVIA              = 12;
        public const uint XONLINE_COUNTRY_BRAZIL               = 13;
        public const uint XONLINE_COUNTRY_BELARUS              = 14;
        public const uint XONLINE_COUNTRY_BELIZE               = 15;
        public const uint XONLINE_COUNTRY_CANADA               = 16;
        public const uint XONLINE_COUNTRY_SWITZERLAND          = 18;
        public const uint XONLINE_COUNTRY_CHILE                = 19;
        public const uint XONLINE_COUNTRY_CHINA                = 20;
        public const uint XONLINE_COUNTRY_COLOMBIA             = 21;
        public const uint XONLINE_COUNTRY_COSTA_RICA           = 22;
        public const uint XONLINE_COUNTRY_CZECH_REPUBLIC       = 23;
        public const uint XONLINE_COUNTRY_GERMANY              = 24;
        public const uint XONLINE_COUNTRY_DENMARK              = 25;
        public const uint XONLINE_COUNTRY_DOMINICAN_REPUBLIC   = 26;
        public const uint XONLINE_COUNTRY_ALGERIA              = 27;
        public const uint XONLINE_COUNTRY_ECUADOR              = 28;
        public const uint XONLINE_COUNTRY_ESTONIA              = 29;
        public const uint XONLINE_COUNTRY_EGYPT                = 30;
        public const uint XONLINE_COUNTRY_SPAIN                = 31;
        public const uint XONLINE_COUNTRY_FINLAND              = 32;
        public const uint XONLINE_COUNTRY_FAROE_ISLANDS        = 33;
        public const uint XONLINE_COUNTRY_FRANCE               = 34;
        public const uint XONLINE_COUNTRY_GREAT_BRITAIN        = 35;
        public const uint XONLINE_COUNTRY_GEORGIA              = 36;
        public const uint XONLINE_COUNTRY_GREECE               = 37;
        public const uint XONLINE_COUNTRY_GUATEMALA            = 38;
        public const uint XONLINE_COUNTRY_HONG_KONG            = 39;
        public const uint XONLINE_COUNTRY_HONDURAS             = 40;
        public const uint XONLINE_COUNTRY_CROATIA              = 41;
        public const uint XONLINE_COUNTRY_HUNGARY              = 42;
        public const uint XONLINE_COUNTRY_INDONESIA            = 43;
        public const uint XONLINE_COUNTRY_IRELAND              = 44;
        public const uint XONLINE_COUNTRY_ISRAEL               = 45;
        public const uint XONLINE_COUNTRY_INDIA                = 46;
        public const uint XONLINE_COUNTRY_IRAQ                 = 47;
        public const uint XONLINE_COUNTRY_IRAN                 = 48;
        public const uint XONLINE_COUNTRY_ICELAND              = 49;
        public const uint XONLINE_COUNTRY_ITALY                = 50;
        public const uint XONLINE_COUNTRY_JAMAICA              = 51;
        public const uint XONLINE_COUNTRY_JORDAN               = 52;
        public const uint XONLINE_COUNTRY_JAPAN                = 53;
        public const uint XONLINE_COUNTRY_KENYA                = 54;
        public const uint XONLINE_COUNTRY_KYRGYZSTAN           = 55;
        public const uint XONLINE_COUNTRY_KOREA                = 56;
        public const uint XONLINE_COUNTRY_KUWAIT               = 57;
        public const uint XONLINE_COUNTRY_KAZAKHSTAN           = 58;
        public const uint XONLINE_COUNTRY_LEBANON              = 59;
        public const uint XONLINE_COUNTRY_LIECHTENSTEIN        = 60;
        public const uint XONLINE_COUNTRY_LITHUANIA            = 61;
        public const uint XONLINE_COUNTRY_LUXEMBOURG           = 62;
        public const uint XONLINE_COUNTRY_LATVIA               = 63;
        public const uint XONLINE_COUNTRY_LIBYA                = 64;
        public const uint XONLINE_COUNTRY_MOROCCO              = 65;
        public const uint XONLINE_COUNTRY_MONACO               = 66;
        public const uint XONLINE_COUNTRY_MACEDONIA            = 67;
        public const uint XONLINE_COUNTRY_MONGOLIA             = 68;
        public const uint XONLINE_COUNTRY_MACAU                = 69;
        public const uint XONLINE_COUNTRY_MALDIVES             = 70;
        public const uint XONLINE_COUNTRY_MEXICO               = 71;
        public const uint XONLINE_COUNTRY_MALAYSIA             = 72;
        public const uint XONLINE_COUNTRY_NICARAGUA            = 73;
        public const uint XONLINE_COUNTRY_NETHERLANDS          = 74;
        public const uint XONLINE_COUNTRY_NORWAY               = 75;
        public const uint XONLINE_COUNTRY_NEW_ZEALAND          = 76;
        public const uint XONLINE_COUNTRY_OMAN                 = 77;
        public const uint XONLINE_COUNTRY_PANAMA               = 78;
        public const uint XONLINE_COUNTRY_PERU                 = 79;
        public const uint XONLINE_COUNTRY_PHILIPPINES          = 80;
        public const uint XONLINE_COUNTRY_PAKISTAN             = 81;
        public const uint XONLINE_COUNTRY_POLAND               = 82;
        public const uint XONLINE_COUNTRY_PUERTO_RICO          = 83;
        public const uint XONLINE_COUNTRY_PORTUGAL             = 84;
        public const uint XONLINE_COUNTRY_PARAGUAY             = 85;
        public const uint XONLINE_COUNTRY_QATAR                = 86;
        public const uint XONLINE_COUNTRY_ROMANIA              = 87;
        public const uint XONLINE_COUNTRY_RUSSIAN_FEDERATION   = 88;
        public const uint XONLINE_COUNTRY_SAUDI_ARABIA         = 89;
        public const uint XONLINE_COUNTRY_SWEDEN               = 90;
        public const uint XONLINE_COUNTRY_SINGAPORE            = 91;
        public const uint XONLINE_COUNTRY_SLOVENIA             = 92;
        public const uint XONLINE_COUNTRY_SLOVAK_REPUBLIC      = 93;
        public const uint XONLINE_COUNTRY_EL_SALVADOR          = 95;
        public const uint XONLINE_COUNTRY_SYRIA                = 96;
        public const uint XONLINE_COUNTRY_THAILAND             = 97;
        public const uint XONLINE_COUNTRY_TUNISIA              = 98;
        public const uint XONLINE_COUNTRY_TURKEY               = 99;
        public const uint XONLINE_COUNTRY_TRINIDAD_AND_TOBAGO  = 100;
        public const uint XONLINE_COUNTRY_TAIWAN               = 101;
        public const uint XONLINE_COUNTRY_UKRAINE              = 102;
        public const uint XONLINE_COUNTRY_UNITED_STATES        = 103;
        public const uint XONLINE_COUNTRY_URUGUAY              = 104;
        public const uint XONLINE_COUNTRY_UZBEKISTAN           = 105;
        public const uint XONLINE_COUNTRY_VENEZUELA            = 106;
        public const uint XONLINE_COUNTRY_VIET_NAM             = 107;
        public const uint XONLINE_COUNTRY_YEMEN                = 108;
        public const uint XONLINE_COUNTRY_SOUTH_AFRICA         = 109;
        public const uint XONLINE_COUNTRY_ZIMBABWE             = 110;

        //
        // Tiers
        //
        public const uint XONLINE_TIER_NEWUSER      = 0;
        public const uint XONLINE_TIER_SILVER       = 3;
        public const uint XONLINE_TIER_GOLD         = 6;
        public const uint XONLINE_TIER_FAMILY_GOLD  = 9;

        public static string UserTierToString(uint tier)
        {
            switch (tier)
            {
            case XOn.XONLINE_TIER_NEWUSER:
                return "None";
            case XOn.XONLINE_TIER_SILVER:
                return "Silver";
            case XOn.XONLINE_TIER_GOLD:
                return "Gold";
            case XOn.XONLINE_TIER_FAMILY_GOLD:
                return "FamilyGold";
            default:
                return tier.ToString();
            }
        }

        //
        // Gamer Profile stuff, used in statsfd
        //
        public const ushort XONLINE_MAX_SETTING_VALUE_BYTES = 1000;
        public const ushort XONLINE_MAX_SETTING_COUNT       = 32;
        public const ushort XONLINE_MAX_SETTING_RESPONSE_COUNT = 128;
        public const ushort XONLINE_MAX_SETTING_USERS       = 16;

        public const uint XSOURCE_NO_VALUE                  = 0;
        public const uint XSOURCE_DEFAULT                   = 1;
        public const uint XSOURCE_TITLE                     = 2;
        public const uint XSOURCE_PERMISSION_DENIED         = 3;

        // these are the enforcement bits applied to the setting ids
        public const uint XPROFILE_SETTING_ENFORCE_ACTIVITY     = 0x01;
        public const uint XPROFILE_SETTING_ENFORCE_UCC          = 0x02;
        public const uint XPROFILE_SETTING_ENFORCE_FRIENDS_ONLY = 0x04;

        public const uint XPROFILE_SETTING_TRANSIENT_ONLY       = 0x08;

        public const uint XPROFILE_SETTING_ENFORCE_CONSOLE_RO   = 0x10;
        public const uint XPROFILE_SETTING_ENFORCE_WEB_RO       = 0x20;
        public const uint XPROFILE_SETTING_ENFORCE_TITLE_RO     = 0x40;
        public const uint XPROFILE_SETTING_ENFORCE_NOT_SHARED   = 0x80;

        public const uint XPROFILE_SETTING_ENFORCE_VIDEO        = 0x100;

        // these are the permissions users can select for themselves
        public const byte XPROFILE_PERMISSION_SHARE_ACTIVITY_NOONE   = 0x01;
        public const byte XPROFILE_PERMISSION_SHARE_ACTIVITY_FRIENDS = 0x02;
        public const byte XPROFILE_PERMISSION_SHARE_UCC_NOONE        = 0x04;
        public const byte XPROFILE_PERMISSION_SHARE_UCC_FRIENDS      = 0x08;
        public const byte XPROFILE_PERMISSION_SHARE_MUSIC_NOONE      = 0x10;
        public const byte XPROFILE_PERMISSION_SHARE_MUSIC_FRIENDS    = 0x20;
        public const byte XPROFILE_PERMISSION_SHARE_VIDEO_OPTION     = 0x40;
        public const byte XPROFILE_PERMISSION_SHARE_VIDEO_EVERYONE   = 0x80;
        public const uint XPROFILE_PERMISSION_SHARE_AUDIO_DATA_COLL = 0x100;

        public const uint XPROFILE_PERMISSIONS                  = 0x10040000;


        // title types
        public const uint TITLE_TYPE_SYSTEM = 0;
        public const uint TITLE_TYPE_STANDARD = 1;
        public const uint TITLE_TYPE_DEMO = 2;
        public const uint TITLE_TYPE_ARCADE = 3;
        public const uint TITLE_TYPE_APPLICATION = 5;

        // achievement flags
        public const uint XACHIEVEMENT_DETAILS_MASK_TYPE = 0x00000007;
        public const uint XACHIEVEMENT_DETAILS_SHOWUNACHIEVED = 0x00000008;
        public const uint XACHIEVEMENT_DETAILS_ACHIEVED_ONLINE = 0x00010000;
        public const uint XACHIEVEMENT_DETAILS_ACHIEVED = 0x00020000;
        public const uint XACHIEVEMENT_DETAILS_NOT_ACHIEVABLE = 0x00040000;
        public const uint XACHIEVEMENT_DETAILS_WAS_NOT_ACHIEVABLE = 0x00080000;

        public const uint XACHIEVEMENT_DETAILS_PLATFORM_MASK = 0x00700000;
        public const uint XACHIEVEMENT_DETAILS_PLATFORM_360 = 0x00100000;
        public const uint XACHIEVEMENT_DETAILS_PLATFORM_PC = 0x00200000;
        public const uint XACHIEVEMENT_DETAILS_PLATFORM_MOBILE = 0x00300000;
        public const uint XACHIEVEMENT_DETAILS_PLATFORM_WEB_GAMES = 0x00400000;
        public const int XACHIEVEMENT_DETAILS_PLATFORM_SHIFT = 20;

        // avatar asset flags
        public const uint XAVATAR_DETAILS_MASK_TYPE = 0x00000007;
        public const uint XAVATAR_DETAILS_SHOWUNACHIEVED = 0x00000008;

        public const uint XAVATAR_DETAILS_STATUS_MASK = 0x010F0000;
        public const uint XAVATAR_DETAILS_ACHIEVED_ONLINE = 0x00010000;
        public const uint XAVATAR_DETAILS_ACHIEVED = 0x00020000;
        public const uint XAVATAR_DETAILS_NOT_ACHIEVABLE = 0x00040000;
        public const uint XAVATAR_DETAILS_WAS_NOT_ACHIEVABLE = 0x00080000;
        public const uint XAVATAR_DETAILS_COLORIZABLE = 0x01000000;

        public const uint XAVATAR_DETAILS_PLATFORM_MASK = 0x00700000;
        public const uint XAVATAR_DETAILS_PLATFORM_360 = 0x00100000;
        public const uint XAVATAR_DETAILS_PLATFORM_PC = 0x00200000;
        public const uint XAVATAR_DETAILS_PLATFORM_MOBILE = 0x00300000;
        public const uint XAVATAR_DETAILS_PLATFORM_WEB_GAMES = 0x00400000;
        public const int XAVATAR_DETAILS_PLATFORM_SHIFT = 20;

        // marketplace genre constants that will be hardcoded into the client
        public const int XONLINE_GENRE_BASE           = 0;
        public const int XONLINE_GENRE_XARCADE      = 116000000;

        //
        // Achievements (statsfd)
        //
        public const ushort XONLINE_MAX_ACHIEVEMENTS = 32;
        public const uint XONLINE_SERVER_ACHIEVEMENT_SEQUENCE = 0xffffffff;
        public const uint XACHIEVEMENT_INVALID_ID = 0xffffffff;

        //
        // Avatar Assets (statsfd)
        //
        public const ushort XONLINE_MAX_AVATAR_ASSETS       = 32;

        // body types that that an asset applies to.
        public const byte XAVATAR_BODY_TYPE_UNKNOWN         = 0x00;
        public const byte XAVATAR_BODY_TYPE_MALE            = 0x01;
        public const byte XAVATAR_BODY_TYPE_FEMALE          = 0x02;
        public const byte XAVATAR_BODY_TYPE_ALL             = 0x03;

        // body component associated with each asset.
        public const uint XAVATAR_COMPONENT_MASK_NONE       = 0x0000;
        public const uint XAVATAR_COMPONENT_MASK_HEAD       = 0x0001;
        public const uint XAVATAR_COMPONENT_MASK_BODY       = 0x0002;
        public const uint XAVATAR_COMPONENT_MASK_HAIR       = 0x0004;
        public const uint XAVATAR_COMPONENT_MASK_SHIRT      = 0x0008;
        public const uint XAVATAR_COMPONENT_MASK_TROUSERS   = 0x0010;
        public const uint XAVATAR_COMPONENT_MASK_SHOES      = 0x0020;
        public const uint XAVATAR_COMPONENT_MASK_HAT        = 0x0040;
        public const uint XAVATAR_COMPONENT_MASK_GLOVES     = 0x0080;
        public const uint XAVATAR_COMPONENT_MASK_GLASSES    = 0x0100;
        public const uint XAVATAR_COMPONENT_MASK_WRISTWEAR  = 0x0200;
        public const uint XAVATAR_COMPONENT_MASK_EARRINGS   = 0x0400;
        public const uint XAVATAR_COMPONENT_MASK_RING       = 0x0800;
        public const uint XAVATAR_COMPONENT_MASK_CARRYABLE  = 0x1000;
        public const uint XAVATAR_COMPONENT_MASK_ALL        = 0x1FFF;

        //
        // Titles (statsfd)
        //
        public const ushort XPROFILE_MAX_ENUM_TITLE         = 32;

        //
        // Leaderboard/Stats API (statsfd)
        //
        public const ushort XONLINE_MAX_STATS_OP_COUNT      = 1000;
        public const ushort XONLINE_MAX_STATS_OP_PARAMS     = 256;
        public const ushort XONLINE_MAX_STATS_OP_PARAM_DATA = 1024;
        public const ushort XONLINE_MAX_STATS_COL_COUNT     = 64;
        public const ushort XONLINE_MAX_STATS_ROW_COUNT     = 1000;
        public const ushort XONLINE_MAX_STATS_SPEC_COUNT    = 1000;
        public const ushort XONLINE_MAX_STATS_USER_COUNT    = 101;
        public const ushort XONLINE_MAX_STATS_ENUM_COUNT    = 100;
        public const ushort XONLINE_MAX_STATS_ENUM_SPEC_COUNT = 10;
        public const ushort XONLINE_MAX_STATS_ESTIMATE_RATING_COUNT = 101;
        public const ushort XONLINE_MAX_STATS_ATTACHMENT_COUNT = 65535; //in xlast it is USHORT

        //
        // liveinfo
        //
        public const ushort XONLINE_MAX_LIVEINFO_CONFIG_NAME_LENGTH = 64;

        //
        // xsig
        //
        public const uint XONLINE_SIG_MAX_CONTENT_TUPLES    = 32;

        //
        // parental controls
        //
        public const short XONLINE_MAX_PARENTAL_CONTROLS_SOURCE_LENGTH = 100;

        //
        // Ids
        //
        public class XboxId
        {
            public const UInt64 Mask                = 0xFFFF000000000000;
            public const UInt64 UserBase            = 0x0009000000000000;
            public const UInt64 XboxMachineBase     = 0x0009000000000000;
            public const UInt64 XenonConsoleBase    = 0xF000000000000000;
            public const UInt64 XenonMachineBase    = 0xFA00000000000000;
            public const UInt64 PcMachineBase       = 0xFB00000000000000;
            public const UInt64 MobileMachineBase   = 0xFC00000000000000;

            // note this is not a real machine base.  xbox.com is  faking
            // machine ids by passing session ids with this 2 byte prefix

            public const UInt64 XboxComMachineBase  = 0xFFED000000000000;


            public static bool IsUserPuid(UInt64 id)          { return (id & Mask) == UserBase; }
            public static bool IsXboxMachinePuid(UInt64 id)   { return (id & Mask) == XboxMachineBase; }
            public static bool IsXenonMachinePuid(UInt64 id)  { return (id & Mask) == XenonMachineBase; }
            public static bool IsPcMachinePuid(UInt64 id)     { return (id & Mask) == PcMachineBase; }
            public static bool IsMobileMachinePuid(UInt64 id) { return (id & Mask) == MobileMachineBase; }
            public static bool IsXboxcomMachinePuid(UInt64 id) { return (id & Mask) == XboxComMachineBase; }    // Note: Intentionally omitted from IsMachinePuid (it's not a real machine we can verify)
            public static bool IsMachinePuid(UInt64 id)       { return IsXboxMachinePuid(id) || IsXenonMachinePuid(id) || IsPcMachinePuid(id) || IsMobileMachinePuid(id); }

            public static byte GetPlatformType(UInt64 id)
            {
                if(IsXboxMachinePuid(id))
                {
                    return XOn.XPLT_XBOX1;
                }
                else if(IsXenonMachinePuid(id))
                {
                    return XOn.XPLT_XBOX360;
                }
                else if(IsPcMachinePuid(id))
                {
                    return XOn.XPLT_PC;
                }
                else if(IsMobileMachinePuid(id))
                {
                    return XOn.XPLT_MOBILE;
                }
                else if(IsXboxcomMachinePuid(id))
                {
                    return XOn.XPLT_WEB;
                }
                else
                {
                    throw new Exception(string.Format("Invalid platform type. Machine-id=0x{0}", id));
                }
            }

        }

        // -----------------------------------------------------------------------------
        // Platform types
        // These constants are used by CAuthData3 and SGADDR2 to identify the platform
        // type
        // -----------------------------------------------------------------------------
        public const byte XPLT_XBOX1            = 0;
        public const byte XPLT_XBOX360          = 1;
        public const byte XPLT_PC               = 2;
        public const byte XPLT_INTERNAL         = 3;
        public const byte XPLT_WEB              = 4;
        public const byte XPLT_INTERNAL_XBOXCOM = 5;
        public const byte XPLT_INTERNAL_ZUNE    = 6;
        public const byte XPLT_INTERNAL_XNA     = 7;
        public const byte XPLT_INTERNAL_WGX     = 8;

        public const byte XPLT_ZUNEV1           = 9;
        public const byte XPLT_ZUNEV2           = 10;
        public const byte XPLT_MEDIA_CENTER     = 11;
        public const byte XPLT_ZUNEV3           = 12;
        public const byte XPLT_ZUNE_MOBILE      = 13;

        public const byte XPLT_INTERNAL_LIVEN   = 14;
        public const byte XPLT_MOBILE           = 15;
        public const byte XPLT_WEB_GAMES        = 16;

        public const byte XPLT_INVALID          = 255;


        //
        // Console audit list (statsfd)
        //
        public const ushort XONLINE_MAX_CONSOLE_AUDIT_LIST = 100;

        //
        // Offers
        //
        public const ulong FREE_GAMERTAG_OFFER = 0xFFFE07D10AA00002;
        public const ulong SILVER_OFFER = 0xFFFE07D180000011;
    }


    // -----------------------------------------------------------------------------
    // Xbox Live Http Headers (Internal) - Never seen by a client
    // -----------------------------------------------------------------------------
    public static class XHttpHdr
    {
        public const string XPLT                = "XPLT";                     // SGInfo
        public const string XPLT_I              = "XPLTOnBehalfOf";           // SGInfo
        public const string SGIPPORT            = "SGIPPort";                 // SGInfo, XRLScan
        public const string SERVERPORT          = "ServerPort";               // SGInfo, XRLScan
        public const string HTTPAUTHDATA        = "HTTPAuthData";             // SGInfo
        public const string BUNDLEDAUTHDATA     = "BundledAuthData";          // SGInfo
        public const string AUTHZ               = "AuthZ";                    // AAInfo
        public const string LOADBALANCER_ISSSL  = "X-LB-Is-Ssl";              // SSL LB -> AAModule
        public const string CERT_SUBJECT        = "X-LB-Cert-Subject-Name";   // SSL LB -> AAModule
        public const string CERT_THUMBPRINT     = "X-LB-Cert-Thumbprint";     // SSL LB -> AAModule
        public const string CERT_EKULIST        = "X-LB-Cert-EKU-List";       // SSL LB -> AAModule
        public const string SUBJECTNAME         = "Subject-Name";             // WebSG
        public const string CLIENTIPPORT        = "Client-IP-Port";           // WebSG
        public const string REQUESTID           = "RequestId";                // WebSG
        public const string WEBCACHEREQUEST     = "WebCacheSource";           // WebCache, Query
        public const string HEADERCOLLECTION    = "HTTPHeaderCollection";     // LiveCache
        public const string THMSESSIONID        = "THM_session_id";           // LiveCache, Billing


        public static bool IsKnownInternalHeader(string header)
        {
            if (String.IsNullOrEmpty(header))
                return false;
            else
                return _InternalHeaders.ContainsKey(header.ToLower());
        }

        static XHttpHdr()
        {
            _InternalHeaders = new Dictionary<string, string>();

            FieldInfo[] fi = typeof(XHttpHdr).GetFields(
                BindingFlags.Static |
                BindingFlags.DeclaredOnly |
                BindingFlags.Public);

            foreach (FieldInfo f in fi)
            {
                try
                {
                    string h = (string)f.GetValue(null);
                    _InternalHeaders[h.ToLower()] = f.Name;
                }
                catch {}  // not much we can do in a static constructor
            }
        }

        private static Dictionary<string, string> _InternalHeaders;

    }

    public static class XDateTime
    {
        public static DateTime Now
        {
            get 
            {
                return DateTime.UtcNow;
            }
        }

        public static string NowStr
        {
            get
            {
                return ToString(XDateTime.Now);
            }
        }

        public static string ToString(DateTime now)
        {
            // Gets a consistently-formatted string of the form:
            //   2010/07/23 23:53:47.487
            //   
            // For 1M iterations, the timings are:
            //   1.877s: str = now.ToString("yyyy/MM/dd HH:mm:ss.fff");
            //   0.440s: the unrolled ugliness below
            // Blech. Sorry.

            char[] charstr = new char[23];
            int idx = 0;
            int n = now.Year;
            charstr[idx++] = (char)('0' + (n / 1000) % 10);
            charstr[idx++] = (char)('0' + (n / 100) % 10);
            charstr[idx++] = (char)('0' + (n / 10) % 10);
            charstr[idx++] = (char)('0' + (n / 1) % 10);
            charstr[idx++] = '/';
            n = now.Month;
            charstr[idx++] = (char)('0' + (n / 10) % 10);
            charstr[idx++] = (char)('0' + (n / 1) % 10);
            charstr[idx++] = '/';
            n = now.Day;
            charstr[idx++] = (char)('0' + (n / 10) % 10);
            charstr[idx++] = (char)('0' + (n / 1) % 10);
            charstr[idx++] = ' ';
            n = now.Hour;
            charstr[idx++] = (char)('0' + (n / 10) % 10);
            charstr[idx++] = (char)('0' + (n / 1) % 10);
            charstr[idx++] = ':';
            n = now.Minute;
            charstr[idx++] = (char)('0' + (n / 10) % 10);
            charstr[idx++] = (char)('0' + (n / 1) % 10);
            charstr[idx++] = ':';
            n = now.Second;
            charstr[idx++] = (char)('0' + (n / 10) % 10);
            charstr[idx++] = (char)('0' + (n / 1) % 10);
            charstr[idx++] = '.';
            n = now.Millisecond;
            charstr[idx++] = (char)('0' + (n / 100) % 10);
            charstr[idx++] = (char)('0' + (n / 10) % 10);
            charstr[idx++] = (char)('0' + (n / 1) % 10);
            return new string(charstr);
        }

    }

}

