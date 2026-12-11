//
// MatchProt.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Matchmaking Service Integration
// Xbox Online Service
//

using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Net;

using xonline.common.mgmt;
using xonline.common.service;

[assembly: XomAreaDefinition(XomAreaName.MatchProxy)]

namespace xonline.common.protocol 
{
    //
    // Matchmaking definitions
    //
    public class MatchDefs
    {
        // this http header is used by stress to direct the match front door at a presence
        // emulator instead of the presence vip.
        public const string AlternatePresenceDestinationHeaderName = "AlternatePresenceDestination";

        public const uint X_MAX_STRING_ATTRIBUTE_LEN                  = 400;
        public const uint X_MAX_BLOB_ATTRIBUTE_LEN                    = 800;

        public const uint X_ATTRIBUTE_SCOPE_MASK                      = 0x80000000;
        public const uint X_ATTRIBUTE_SCOPE_GLOBAL                    = 0x80000000;
        public const uint X_ATTRIBUTE_SCOPE_TITLE_SPECIFIC            = 0x00000000;

        // These are the datatypes that were supported in Xbox 1 matchmaking.
        // In Xenon, the match Attributes sent on the wire are actually Xenon
        // Properties and Contexts. Xenon Property and Context ids use the 
        // X_ATTRIBUTE_XENON_DATATYPE_XXX definitions in the next section, not
        // these definitions.
        //
        // We've chosen to extend this Xbox 1 wiredata object instead of
        // creating a similar but new wiredata object for Xenon. To retain
        // compatibility with both Xbox and Xenon clients, Xenon clients
        // will encode the integer, float, datetime, and context attributes as
        // X_ATTRIBUTE_DATATYPE_INTEGER, and use 64 bits on the wire for
        // all of them. The Xenon client will flag String properties with
        // X_ATTRIBUTE_DATATYPE_STRING before putting them on the wire, so
        // they are processed correctly by these wiredata classes.
        // X_ATTRIBUTE_DATATYPE_BLOB properties are not supported in Xenon.
        //
        // The attribute and parameter names in the generated sql code for Xenon
        // titles will not have this xbox 1 "match" datatype information, so the
        // names in the database match the ids in the xlast file. Therefore the front
        // door will mask out these bits before generating attribute or parameter names
        // for xenon titles.
        public const uint X_ATTRIBUTE_DATATYPE_MASK                   = 0x00F00000;
        public const uint X_ATTRIBUTE_DATATYPE_INTEGER                = 0x00000000;
        public const uint X_ATTRIBUTE_DATATYPE_STRING                 = 0x00100000;
        public const uint X_ATTRIBUTE_DATATYPE_BLOB                   = 0x00200000;
        public const uint X_ATTRIBUTE_DATATYPE_NULL                   = 0x00F00000;

        // see comment above on the usage of these datatypes by xenon titles
        public const uint X_ATTRIBUTE_XENON_DATATYPE_MASK                = 0x70000000;
        public const uint X_ATTRIBUTE_XENON_DATATYPE_CONTEXT             = 0x00000000;
        public const uint X_ATTRIBUTE_XENON_DATATYPE_UINT32              = 0x10000000;
        public const uint X_ATTRIBUTE_XENON_DATATYPE_UINT64              = 0x20000000;
        public const uint X_ATTRIBUTE_XENON_DATATYPE_FLOAT64             = 0x30000000;
        public const uint X_ATTRIBUTE_XENON_DATATYPE_UNICODE             = 0x40000000;
        public const uint X_ATTRIBUTE_XENON_DATATYPE_FLOAT32             = 0x50000000;
        public const uint X_ATTRIBUTE_XENON_DATATYPE_BINARY              = 0x60000000;
        public const uint X_ATTRIBUTE_XENON_DATATYPE_DATETIME            = 0x70000000;

        public const uint X_ATTRIBUTE_ID_MASK                         = 0x0000FFFF;

        // These are not used in the wire protocol. They were defined for use
        // by xmltosql, and are now deprecated.
        public const uint X_ATTRIBUTE_TYPE_MASK                       = 0x0F000000;
        public const uint X_ATTRIBUTE_TYPE_SESSION                    = 0x00000000;
        public const uint X_ATTRIBUTE_TYPE_PARAM                      = 0x02000000;
        public const uint X_ATTRIBUTE_TYPE_BUILTIN                    = 0x03000000;
        public const uint X_ATTRIBUTE_TYPE_CONSTANT                   = 0x05000000;

        public const uint X_ATTRIBUTE_RESERVED                        = ~( X_ATTRIBUTE_SCOPE_MASK       |
                                                                           X_ATTRIBUTE_DATATYPE_MASK    |
                                                                           X_ATTRIBUTE_XENON_DATATYPE_MASK |
                                                                           X_ATTRIBUTE_TYPE_MASK        |
                                                                           X_ATTRIBUTE_ID_MASK );
        // Xbox 1 global attributes
        public const uint X_ATTRIBUTE_XBOX1_SESSION_ID = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_INTEGER
                                                            | 0x00000001;
        public const uint X_ATTRIBUTE_XBOX1_PUB_AVAIL = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_INTEGER
                                                            | 0x00000002;
        public const uint X_ATTRIBUTE_XBOX1_PRIV_AVAIL = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_INTEGER
                                                            | 0x00000003;
        public const uint X_ATTRIBUTE_XBOX1_PUB_CURR = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_INTEGER
                                                            | 0x00000004;
        public const uint X_ATTRIBUTE_XBOX1_PRIV_CURR = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_INTEGER
                                                            | 0x00000005;
        public const uint X_ATTRIBUTE_XBOX1_DISTANCE = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_INTEGER
                                                            | 0x00000006;
        public const uint X_ATTRIBUTE_XBOX1_APPROX_DISTANCE = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_INTEGER
                                                            | 0x00000007;
        public const uint X_ATTRIBUTE_XBOX1_NUM_ATTRS = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_INTEGER
                                                            | 0x00000011;
        public const uint X_ATTRIBUTE_XBOX1_HOST_ADDR = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_BLOB
                                                            | 0x00000012;
        public const uint X_ATTRIBUTE_XBOX1_SESSION_KEY = X_ATTRIBUTE_SCOPE_GLOBAL
                                                            | X_ATTRIBUTE_TYPE_BUILTIN
                                                            | X_ATTRIBUTE_DATATYPE_BLOB
                                                            | 0x00000013;

        //
        // These are special, system defined attributes ids used for non-title
        // specific contexts and properties, and/or special query parameters
        //
        // All of these ids contain this flag, so they will not conflict with
        // title defined contexts and properties generated by xlast.
        //
        // These are also used by the 360 console.
        //
        public const uint X_ATTRIBUTE_SYSTEM_FLAG = 0x00008000;

        //
        // Game type context is either ranked or standard
        //
        public const uint X_ATTRIBUTE_GAME_TYPE = X_ATTRIBUTE_XENON_DATATYPE_CONTEXT
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0xA;

        //
        // Game mode context is defined by the game
        //
        public const uint X_ATTRIBUTE_GAME_MODE = X_ATTRIBUTE_XENON_DATATYPE_CONTEXT
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0xB;


        //
        // The attribute id used to pass the session id to the system FindById stored proc
        //
        public const uint X_ATTRIBUTE_SESSION_ID = X_ATTRIBUTE_XENON_DATATYPE_UINT64
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x3;

        //
        // Imported from client tree:
        //
        // Several XLAST files have these defines, and XLAST's gameconfig.h defines
        // them.  They seem to be unused now but the should not be reused lest we
        // risk breaking existing titles.
        //
        public const uint X_ATTRIBUTE_MAX_PUBLIC_SLOTS = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x4;
        public const uint X_ATTRIBUTE_MAX_PRIVATE_SLOTS = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x5;
        public const uint X_ATTRIBUTE_OPEN_PUBLIC_SLOTS = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x6;
        public const uint X_ATTRIBUTE_OPEN_PRIVATE_SLOTS = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x7;
        public const uint X_ATTRIBUTE_FILLED_PUBLIC_SLOTS = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x8;
        public const uint X_ATTRIBUTE_FILLED_PRIVATE_SLOTS = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x9;

        //
        // Client properties used to write to skill leaderboards 
        // (not consumed by match backend)
        //
        public const uint X_ATTRIBUTE_RELATIVE_SCORE = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0xA;

        public const uint X_ATTRIBUTE_SESSION_TEAM = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0xB;

 

        //
        // Client properties written at the session level to override TrueSkill parameters
        // (not consumed by match backend)
        //
        public const uint X_ATTRIBUTE_PLAYER_PARTIAL_PLAY_PERCENTAGE = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0xC;
        public const uint X_ATTRIBUTE_PLAYER_SKILL_UPDATE_WEIGHTING_FACTOR = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0xD;
        public const uint X_ATTRIBUTE_SESSION_SKILL_BETA = X_ATTRIBUTE_XENON_DATATYPE_FLOAT64
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0xE;
        public const uint X_ATTRIBUTE_SESSION_SKILL_TAU = X_ATTRIBUTE_XENON_DATATYPE_FLOAT64
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0xF;
        public const uint X_ATTRIBUTE_SESSION_SKILL_DRAW_PROBABILITY =  X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x10;

        //
        // Attachment size is written to a leaderboard when the entry qualifies for
        // a gamerclip.  The rating can be retrieved via XUserEstimateRankForRating.
        // (not consumed by match backend)
        //
        public const uint X_ATTRIBUTE_ATTACHMENT_SIZE = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x11;

        //
        // Attribute passed as parameter to session findbyid list
        //
        public const uint X_ATTRIBUTE_SESSION_ID_LIST = X_ATTRIBUTE_XENON_DATATYPE_BINARY
                                                 | X_ATTRIBUTE_DATATYPE_BLOB
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x12;

        // 
        // Gamer properties
        //
        public const uint X_ATTRIBUTE_GAMER_ZONE = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x101;
        public const uint X_ATTRIBUTE_GAMER_COUNTRY = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x102;
        public const uint X_ATTRIBUTE_GAMER_LANGUAGE = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x103;
        public const uint X_ATTRIBUTE_GAMER_RATING = X_ATTRIBUTE_XENON_DATATYPE_FLOAT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x104;
        public const uint X_ATTRIBUTE_GAMER_MU = X_ATTRIBUTE_XENON_DATATYPE_FLOAT64
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x105;
        public const uint X_ATTRIBUTE_GAMER_SIGMA = X_ATTRIBUTE_XENON_DATATYPE_FLOAT64
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x106;
        public const uint X_ATTRIBUTE_GAMER_PUID = X_ATTRIBUTE_XENON_DATATYPE_UINT64
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x107;
        public const uint X_ATTRIBUTE_AFFILIATE_VALUE = X_ATTRIBUTE_XENON_DATATYPE_UINT64
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x108;
        public const uint X_ATTRIBUTE_GAMER_HOSTNAME = X_ATTRIBUTE_XENON_DATATYPE_UNICODE
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x109;
        public const uint X_ATTRIBUTE_SESSION_SCORE = X_ATTRIBUTE_XENON_DATATYPE_FLOAT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x10A;
        
        // why did platform type/lock start over at 0x201?  We don't know.  Maybe these aren't "gamer properties"?
        public const uint X_ATTRIBUTE_PLATFORM_TYPE = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x201;
        public const uint X_ATTRIBUTE_PLATFORM_LOCK = X_ATTRIBUTE_XENON_DATATYPE_UINT32
                                                 | X_ATTRIBUTE_SYSTEM_FLAG
                                                 | 0x202;


        // list of system attributes that may have weights associated with them, when used 
        // as parameters to a weighted search query.  
        public static uint[] rgWeightablePlatformAttrs = 
        {
            X_ATTRIBUTE_GAMER_ZONE,
            X_ATTRIBUTE_GAMER_COUNTRY,
            X_ATTRIBUTE_GAMER_LANGUAGE,
            X_ATTRIBUTE_GAMER_RATING,
            X_ATTRIBUTE_GAMER_MU,
            X_ATTRIBUTE_GAMER_SIGMA
        };

        // Game type context values
        public const uint X_ATTRIBUTE_GAME_TYPE_RANKED = 0;
        public const uint X_ATTRIBUTE_GAME_TYPE_STANDARD = 1;

        // maximum and default values for legacy xbox 1 titles
        public const uint XMATCH_SCHEMA_MAX_TITLE_QUERIES           = 30;
        public const uint XMATCH_SCHEMA_MAX_CONSTS                  = 50;
        public const uint XMATCH_SCHEMA_MAX_QUERY_NAME_LEN          = 32;
        public const uint XMATCH_SCHEMA_MAX_ATTR_NAME_LEN           = 28;
        public const uint XMATCH_SCHEMA_MAX_CONST_NAME_LEN          = 28;
        public const uint XMATCH_SCHEMA_MAX_PARAM_NAME_LEN          = 24;
        public const uint XMATCH_SCHEMA_MAX_QUERY_FILTERS           = 20;
        public const uint XMATCH_SCHEMA_MAX_QUERY_SORTOPS           = 20;
        public const uint XMATCH_SCHEMA_MAX_QUERY_RETURNS           = 40;

        public const uint XMATCH_SCHEMA_DEFAULT_SESSION_EXPIRATION  = 86400;
        public const uint XMATCH_SCHEMA_DEFAULT_MAX_QUERY_RESULTS   = 25;
        public const uint XMATCH_SCHEMA_DEFAULT_MAX_CONSTS          = 50;

        // default values for the social match attributes
        public const uint X_ATTRIBUTE_GAMER_ZONE_DEFAULT            = 1;
        public const uint X_ATTRIBUTE_GAMER_COUNTRY_DEFAULT         = 103;
        public const uint X_ATTRIBUTE_GAMER_LANGUAGE_DEFAULT        = 1;
        public const float X_ATTRIBUTE_GAMER_RATING_DEFAULT         = 58.72f;
        public const double X_ATTRIBUTE_GAMER_MU_DEFAULT            = 3.0d;
        public const double X_ATTRIBUTE_GAMER_SIGMA_DEFAULT         = 1.0d;

        // NOTE: Changing these values impacts both the client and the server.

        // Built-in attributes should not account against X_MATCH_MAX_TITLE_SCHEMA_ATTRS
        // this constant should be adjusted when adding new built-in schema attributes
        public const uint X_MATCH_NUM_BUILTIN_SCHEMA_ATTRS            = 12;
        public const uint X_MATCH_MAX_TITLE_SCHEMA_ATTRS              = 50;
        public const uint X_MATCH_MAX_TOTAL_SCHEMA_ATTRS              = X_MATCH_NUM_BUILTIN_SCHEMA_ATTRS + X_MATCH_MAX_TITLE_SCHEMA_ATTRS;

        public const uint X_MATCH_MAX_QUERY_PARAMS                    = X_MATCH_MAX_TOTAL_SCHEMA_ATTRS;
        public const uint X_MATCH_MAX_WEIGHTED_QUERY_PARAMS_PER_REQ   = 20; 
        public const uint X_MATCH_MAX_QUERY_RESULTS                   = 50;
        public const uint X_MATCH_MAX_ATTRIBUTE_DATA                  = 4096;
        public const uint X_MATCH_MAX_SESSION_LIST_IDS                = 100;

        // NOTES ON PARAMS:

        // X_MATCH_MAX_QUERY_PARAMS is used to express both the max number of params you can declare 
        // for a matchmaking query (in XLAST) and the max number you can pass in one request for that query

        // X_MATCH_MAX_WEIGHTED_PARAMS_PER_REQUEST is the max number of weighted params that can be passed 
        // in a single request for a single query.  This plus the number of non-weighted params will need 
        // to add up to <= X_MATCH_MAX_QUERY_PARAMS

        // both of the above constants have the complication that they include system-defined params and
        // title-defined params.  Right now, there are 12 system-defined params (NUM_BUILTIN_SCHEMA_ATTRS)
        // which we have to assume are always used.  The practical max # of title defined params is 50, 
        // because that's how many attributes they can declare (MAX_TITLE_SCHEMA_ATTRS) and you can't have 
        // a param without a corresponding attr.  12+50 = 62... we have a 

        // Values for MatchSearch.wFlags
        public const ushort XONLINE_MATCH_SEARCH_FLAG_NAT_TYPE_MASK    = 0x0003; // Contains the NAT type of the calling client, one of XONLINE_NAT_xxx
        public const ushort XONLINE_MATCH_SEARCH_FLAG_WEIGHTEDSORT     = 0x4000; // Indicates that the client wants weighted sort semantics for match search results.
        public const ushort XONLINE_MATCH_SEARCH_FLAG_NO_CACHE         = 0x8000; // Don't use the session cache for this search
        public const ushort XONLINE_MATCH_SEARCH_FLAGS_RESERVED        = unchecked((ushort)
                                                                         ~(XONLINE_MATCH_SEARCH_FLAG_NAT_TYPE_MASK |
                                                                          XONLINE_MATCH_SEARCH_FLAG_WEIGHTEDSORT |
                                                                          XONLINE_MATCH_SEARCH_FLAG_NO_CACHE));

        // Lengths of byte arrays used by Match protocols
        public const uint X_MATCH_KEY_EXCHANGE_KEY_LEN                = 16;
        public const uint X_MATCH_HOST_ADDRESS_LEN                    = 36;

        // XNKID definitions
        public const byte XNET_XNKID_MASK                             = 0xF0;    // Mask of flag bits in first byte of XNKID
        public const byte XNET_XNKID_NAT_MASK                         = 0x30;    // Mask of NAT bits for Match create in first byte of XNKID
        public const byte XNET_XNKID_DBINDEX_MASK                     = 0x0F;    // Mask of DB index the session is on for Match-created XNKIDs
        public const byte XNET_XNKID_SYSTEM_LINK                      = 0x00;    // Peer to peer system link session
        public const byte XNET_XNKID_ONLINE_PEER                      = 0x80;    // Peer to peer online session
        public const byte XNET_XNKID_ONLINE_SERVER                    = 0xC0;    // Client to server online session
        public const byte XNET_XNKID_ONLINE_TITLESERVER               = 0xE0;    // Client to title server online session

        // XNKID helper functions
        //
        //  The high four bits of xnkid are flags:
        //
        //  |0|0|x|x| = system link XNKID, xbox hosted
        //  |1|0|x|x| = online XNKID, xbox hosted
        //  |1|1|0|x| = online XNKID, pc server hosted
        //  |1|1|1|x| = online XNKID, title server (note: we should never get this as they should look like xbox hosted)
        //
        // NOTE: In a Matchmaking create call, the lower 2 bits of the high nibble are the NAT type for xbox hosted games
        // (which due to a legacy bug often get sent up looking like system link).
        //
        public static bool XNetXnKidIsSystemLink( ulong xnkid )        { return XNetXnKidGetServerType( xnkid ) == XNET_XNKID_SYSTEM_LINK; }
        public static bool XNetXnKidIsOnlinePeer( ulong xnkid )        { return XNetXnKidGetServerType( xnkid ) == XNET_XNKID_ONLINE_PEER; }
        public static bool XNetXnKidIsOnlineServer( ulong xnkid )      { return XNetXnKidGetServerType( xnkid ) == XNET_XNKID_ONLINE_SERVER; }
        public static bool XNetXnKidIsOnlineTitleServer( ulong xnkid ) { return XNetXnKidGetServerType( xnkid ) == XNET_XNKID_ONLINE_TITLESERVER; }
        public static byte XNetXnKidGetServerType( ulong xnkid )       
        { 
            if( ( xnkid & 0xC0 ) == 0xC0 )
            {
                return (byte)( xnkid & 0xE0 );
            }
            return (byte)( xnkid & 0xC0 );
        }
        public static byte XNetXnKidGetNatType( ulong xnkid ) 
        { 
            if( XNetXnKidIsSystemLink( xnkid ) ||
                XNetXnKidIsOnlinePeer( xnkid ) )
            {
                return (byte)( ( xnkid & XNET_XNKID_NAT_MASK ) >> 4 );
            }
            return 0;
        }
        public static byte XNetXnKidGetDatabaseIndex( ulong xnkid )    { return (byte)( xnkid & XNET_XNKID_DBINDEX_MASK ); }

        // NAT types
        public const byte XONLINE_NAT_UNKNOWN                         = 0;
        public const byte XONLINE_NAT_OPEN                            = 1;
        public const byte XONLINE_NAT_MODERATE                        = 2;
        public const byte XONLINE_NAT_STRICT                          = 3;

        // Default proc Ids used by legacy xbox 1 title config
        public const uint XMATCH_QUERY_TYPE_NORMAL                    = 0;
        public const uint XMATCH_QUERY_TYPE_FINDFROMID                = 1;
        public const uint XMATCH_QUERY_TYPE_AGGREGATE                 = 2;
        public const uint XMATCH_QUERY_TYPE_INVALID                   = 0xffffffff;

        // Filter operations Ids for legacy xbox 1 title config
        public const uint XMATCH_FILTEROP_EQUALS                      = 0;
        public const uint XMATCH_FILTEROP_NOTEQUALS                   = 1;
        public const uint XMATCH_FILTEROP_LESSEQUAL                   = 2;
        public const uint XMATCH_FILTEROP_GREATEREQUAL                = 3;
        public const uint XMATCH_FILTEROP_LESS                        = 4;
        public const uint XMATCH_FILTEROP_GREATER                     = 5;
        public const uint XMATCH_FILTEROP_INVALID                     = 0xffffffff;

        // Sort types for legacy xbox 1 title config
        public const uint XMATCH_SORTOP_ASCENDING                     = 0;
        public const uint XMATCH_SORTOP_DESCENDING                    = 1;
        public const uint XMATCH_SORTOP_NEAR                          = 2;
        public const uint XMATCH_SORTOP_FAR                           = 3;
        public const uint XMATCH_SORTOP_INVALID                       = 0xffffffff;

        // Return types for legacy xbox 1 title config 
        public const uint XMATCH_RETURN_TYPE_NORMAL                   = 0;
        public const uint XMATCH_RETURN_TYPE_AVERAGE                  = 1;
        public const uint XMATCH_RETURN_TYPE_SUM                      = 2;
        public const uint XMATCH_RETURN_TYPE_MINIMUM                  = 3;
        public const uint XMATCH_RETURN_TYPE_MAXIMUM                  = 4;
        public const uint XMATCH_RETURN_TYPE_COUNT                    = 5;
        public const uint XMATCH_RETURN_TYPE_INVALID                  = 0xffffffff;
        
        // Reserved title search sproc indices
        public const uint X_SSINDEX_GET_SESSION                       = 0xFFFFFFFF; // special sproc to retrieve session by session id
        public const uint X_SSINDEX_GET_SESSION_ATTRIBUTES            = 0xFFFFFFFE; // special sproc to retrieve session by session id with attributes
        public const uint X_SSINDEX_GET_SESSION_LIST                  = 0xFFFFFFFD; // special sproc to retrieve a list of sessions by id
        public const uint XMATCH_QUERYID_FLAG_SUMMARY_QUERY           = 0x80000000; // special flag on summary queries so front door can recognize them for caching
        public const uint XMATCH_QUERYID_FLAG_RESERVED                = 0x7FFF0000;

        // Some limitations on game type and mode
        public const uint XMATCH_MAX_GAMETYPE                         = 0x02;
        public const uint XMATCH_MAX_GAMEMODE                         = 0x3e;

        // Some helper functions to make code using the flags defined
        // above more readable.
        public static bool IsAttributeGlobal(uint attributeId)
        {
            return (attributeId & X_ATTRIBUTE_SCOPE_MASK)
                == X_ATTRIBUTE_SCOPE_GLOBAL;
        }

        public static bool IsAttributeTitleSpecific(uint attributeId)
        {
            return (attributeId & X_ATTRIBUTE_SCOPE_MASK)
                == X_ATTRIBUTE_SCOPE_TITLE_SPECIFIC;
        }

        public static bool IsAttributeIdValid(uint attributeId)
        {
            return (attributeId & X_ATTRIBUTE_RESERVED) == 0;
        }

        public static bool IsAttributeTypeConst(uint attributeId)
        {
            return (attributeId & X_ATTRIBUTE_TYPE_CONSTANT) 
                == X_ATTRIBUTE_TYPE_CONSTANT;
        }

        public static bool IsSystemAttribute(uint attributeId)
        {
            return (attributeId & X_ATTRIBUTE_SYSTEM_FLAG) 
                == X_ATTRIBUTE_SYSTEM_FLAG;
        }

        public static uint AttributeDatatype(uint attributeId)
        {
            return attributeId & X_ATTRIBUTE_DATATYPE_MASK;
        }

        public static uint AttributeXenonDatatype(uint attributeId)
        {
            return attributeId & X_ATTRIBUTE_XENON_DATATYPE_MASK;
        }

        public static uint AttributeType(uint attributeId)
        {
            return attributeId & X_ATTRIBUTE_TYPE_MASK;
        }

        public static bool IsAttributeTypeSession(uint attributeId)
        {
            return AttributeType(attributeId) == X_ATTRIBUTE_TYPE_SESSION;
        }

        public static bool IsAttributeTypeParam(uint attributeId)
        {
            return AttributeType(attributeId) == X_ATTRIBUTE_TYPE_PARAM;
        }

        // this is only used by xbox 1.  360 "builtin" attributes are called "system" attributes,  
        // and you should use IsSystemAttribute() to determine if your attr is one of those.
        public static bool IsAttributeTypeBuiltin(uint attributeId)
        {
            return AttributeType(attributeId) == X_ATTRIBUTE_TYPE_BUILTIN;
        }

        public static bool IsAttributeDatatypeInt(uint attributeId)
        {
            return AttributeDatatype(attributeId) == X_ATTRIBUTE_DATATYPE_INTEGER;
        }

        public static bool IsAttributeDatatypeString(uint attributeId)
        {
            return AttributeDatatype(attributeId) == X_ATTRIBUTE_DATATYPE_STRING;
        }

        public static bool IsAttributeDatatypeBlob(uint attributeId)
        {
            return AttributeDatatype(attributeId) == X_ATTRIBUTE_DATATYPE_BLOB;
        }

        public static bool IsAttributeDatatypeNull(uint attributeId)
        {
            return AttributeDatatype(attributeId) == X_ATTRIBUTE_DATATYPE_NULL;
        }

        public static bool IsSearchSystemFindByIdQuery(uint procedureIndex)
        {
            return (procedureIndex == X_SSINDEX_GET_SESSION) || (procedureIndex == X_SSINDEX_GET_SESSION_ATTRIBUTES) || (procedureIndex == X_SSINDEX_GET_SESSION_LIST);
        }

        public static bool IsSearchSummaryQuery(uint procedureIndex)
        {
            if (IsSearchSystemFindByIdQuery(procedureIndex))
            {
                // This is a system FindById query, therefore it is not a
                // summary query
                return false;
            }
            if ((XMATCH_QUERYID_FLAG_SUMMARY_QUERY & procedureIndex) != 0)
            {
                // the XMATCH_QUERYID_FLAG_SUMMARY_QUERY flag is set,
                // so this is a summary query
                return true;
            }
            return false;
        }

        public static bool IsSummaryQuery(uint procedureIndex)
        {
            return ((XMATCH_QUERYID_FLAG_SUMMARY_QUERY & procedureIndex) != 0);
        }

        public static bool IsValidQueryProcId(uint procedureIndex)
        {
            return (0 == (XMATCH_QUERYID_FLAG_RESERVED & procedureIndex));
        }

        public static byte SearchFlagsNatType(ushort flags)
        {
            return (byte)(flags & XONLINE_MATCH_SEARCH_FLAG_NAT_TYPE_MASK);
        }

        public static bool AreSearchFlagsValid(ushort flags)
        {
            return (MatchDefs.XONLINE_MATCH_SEARCH_FLAGS_RESERVED & flags) == 0;
        }

        public static bool IsSearchFlagNoCacheSet(ushort flags)
        {
            return (MatchDefs.XONLINE_MATCH_SEARCH_FLAG_NO_CACHE & flags) != 0;
        }

        public static bool IsWeightedSortFlagSet(ushort flags)
        {
            return (MatchDefs.XONLINE_MATCH_SEARCH_FLAG_WEIGHTEDSORT & flags) != 0;
        }

        public static uint GetQueryTypeFromString(string strQueryType)
        {
            uint uiQueryType;
            switch(strQueryType.ToUpper())
            {
                default:
                    uiQueryType = XMATCH_QUERY_TYPE_INVALID;
                    break;
                case "NORMAL":
                    uiQueryType = XMATCH_QUERY_TYPE_NORMAL;
                    break;
                case "FINDFROMID":
                    uiQueryType = XMATCH_QUERY_TYPE_FINDFROMID;
                    break;
                case "AGGREGATE":
                    uiQueryType = XMATCH_QUERY_TYPE_AGGREGATE;
                    break;
            }

            return uiQueryType;
        }

        public static uint GetFilterOpFromString(string strFilterOp)
        {
            uint uiFilterOp;

            switch(strFilterOp)
            {
                default:
                    uiFilterOp = XMATCH_FILTEROP_INVALID;
                    break;
                case "==":
                    uiFilterOp = XMATCH_FILTEROP_EQUALS;
                    break;
                case "!=":
                    uiFilterOp = XMATCH_FILTEROP_NOTEQUALS;
                    break;
                case "<=":
                    uiFilterOp = XMATCH_FILTEROP_LESSEQUAL;
                    break;
                case ">=":
                    uiFilterOp = XMATCH_FILTEROP_GREATEREQUAL;
                    break;
                case "<":
                    uiFilterOp = XMATCH_FILTEROP_LESS;
                    break;
                case ">":
                    uiFilterOp = XMATCH_FILTEROP_GREATER;
                    break;
            }

            return uiFilterOp;
        }

        public static uint GetSortOpFromString(string strSortType)
        {
            uint uiSortType;

            switch(strSortType.ToUpper())
            {
                default:
                    uiSortType = XMATCH_SORTOP_INVALID;
                    break;
                case "ASCENDING":
                    uiSortType = XMATCH_SORTOP_ASCENDING;
                    break;
                case "DESCENDING":
                    uiSortType = XMATCH_SORTOP_DESCENDING;
                    break;
                case "NEAR":
                    uiSortType = XMATCH_SORTOP_NEAR;
                    break;
                case "FAR":
                    uiSortType = XMATCH_SORTOP_FAR;
                    break;
            }

            return uiSortType;
        }

        public static uint GetReturnTypeFromString(string strReturnType)
        {
            uint uiReturnType;

            switch(strReturnType.ToUpper())
            {
                default:
                    uiReturnType = XMATCH_RETURN_TYPE_INVALID;
                    break;
                case "NORMAL":
                    uiReturnType = XMATCH_RETURN_TYPE_NORMAL;
                    break;
                case "AVERAGE":
                    uiReturnType = XMATCH_RETURN_TYPE_AVERAGE;
                    break;
                case "SUM":
                    uiReturnType = XMATCH_RETURN_TYPE_SUM;
                    break;
                case "MINIMUM":
                    uiReturnType = XMATCH_RETURN_TYPE_MINIMUM;
                    break;
                case "MAXIMUM":
                    uiReturnType = XMATCH_RETURN_TYPE_MAXIMUM;
                    break;
                case "COUNT":
                    uiReturnType = XMATCH_RETURN_TYPE_COUNT;
                    break;
            }

            return uiReturnType;
        }

        public static byte[] SessionIdListToBytes(ulong []rgqwSessionIds)
        {
            return SessionIdListToBytes(rgqwSessionIds, false);
        }

        public static byte[] SessionIdListToBytes(ulong []rgqwSessionIds, bool swapBytes)
        {
            byte[] rgbSessionIds = new byte[rgqwSessionIds.Length * 8];
            BinaryWriter writer = new BinaryWriter(new MemoryStream(rgbSessionIds));

            // This is when creating the varbinary on SQL server so the conversion operators work
            // correctly
            if(swapBytes)
            {
                foreach(ulong qwSessionId in rgqwSessionIds)
                {
                    long l = IPAddress.HostToNetworkOrder((long)qwSessionId);
                    writer.Write(l);
                }
            }
            else
            {
                foreach(ulong qwSessionId in rgqwSessionIds)
                {
                    writer.Write((ulong)qwSessionId);
                }
            }

            return rgbSessionIds;
        }

        public static ulong[] SessionIdListFromBytes(byte []rgbSessionIds)
        {
            if(0 != (rgbSessionIds.Length & 0x3))
            {
                throw new ArgumentException("MatchDefs.SessionIdListFromBytes: Binary data was not a multiple of 8 bytes");
            }

            BinaryReader reader = new BinaryReader(new MemoryStream(rgbSessionIds));

            int cIds = rgbSessionIds.Length >> 3;
            ulong []rgqwSessionIds = new ulong[cIds];

            for(int i = 0; i < cIds; ++i)
            {
                rgqwSessionIds[i] = reader.ReadUInt64();
            }

            return rgqwSessionIds;
        }


        // ----------------------------------------------------------------------
        // GetGameTypeFromSessionId - retrieves the game type encoded into a session id
        // ----------------------------------------------------------------------
        public static byte GetGameTypeFromSessionId(ulong sessionId)
        {
            // the GameType is the lowest 2 bits of the third nibble from the bottom.
            // TODOTHEOM: modify either this function or GetGameType(from attributes) so that
            // they handle the fact that Xbox1 titles current set FF in the type/mode nibbles
            // of the sessionid.  (also applies to GetGameMode)
            // (xbox 1 titles don't have type/mode, so they should return 0 and 0.
            return (byte)((sessionId & 0x0300) >> 8);
        }


        // ----------------------------------------------------------------------
        // GetGameTypeFromSessionId - retrieves the game type encoded into a session id
        // ----------------------------------------------------------------------
        public static byte GetGameModeFromSessionId(ulong sessionId)
        {
            // the game mode is the 4th nibble from the bottom, plus the highest 2 bits
            // of the third nibble from the bottom.  (6 bits total)
            return (byte)((sessionId & 0xFF00) >> 10);
        }

        public static uint GetBucketIdFromSessionId(ulong qwSessionId)
        {
            byte bType = GetGameTypeFromSessionId(qwSessionId);
            byte bMode = GetGameModeFromSessionId(qwSessionId);
            byte bRRId = XNetXnKidGetDatabaseIndex(qwSessionId);
            return (uint)((bType << 16) | (bMode << 8) | bRRId);
        }
        
    }

    public class XNADDR : WireData
    {
        [WireInfo(HexString=true)]
        public uint                 ina;
        [WireInfo(HexString=true)]
        public uint                 inaOnline;
        public ushort               wPortOnline;
        [WireInfo(ArraySize=6)]
        public byte[]               abEnet;
        public SGADDR               sgaddr; // defined in sgprot.cs

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            // Allocate members the user has not set explicitly
            if( null == abEnet )
            {
                abEnet = new byte[ 6 ];
            }
            if( null == sgaddr )
            {
                sgaddr = new SGADDR();
            }

            binaryWriter.Write(ina);
            binaryWriter.Write(inaOnline);
            binaryWriter.Write(wPortOnline);
            binaryWriter.Write(abEnet);
            sgaddr.WriteStream(binaryWriter);
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                ina = (uint)binaryReader.ReadInt32();
                inaOnline = (uint)binaryReader.ReadInt32();
                wPortOnline = (ushort)binaryReader.ReadInt16();
                abEnet = new byte[6];
                binaryReader.Read(abEnet, 0, 6);
                sgaddr = new SGADDR();
                sgaddr.ReadStream(binaryReader);
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_9, 
                    "Reached end of stream trying to read XNADDR", e);
            }
            return this;
        }

        public XNADDR Copy()
        {
            XNADDR xnaddr = new XNADDR();
            xnaddr.ina                  = ina;
            xnaddr.inaOnline            = inaOnline;
            xnaddr.wPortOnline          = wPortOnline;
            xnaddr.abEnet               = new byte[6];
            Array.Copy(abEnet, xnaddr.abEnet, 6);

            xnaddr.sgaddr = new SGADDR();
            xnaddr.sgaddr.inaSg         = sgaddr.inaSg;
            xnaddr.sgaddr.dwSpiSg       = sgaddr.dwSpiSg;
            xnaddr.sgaddr.qwXboxId      = sgaddr.qwXboxId; 
            xnaddr.sgaddr.abReserved    = sgaddr.abReserved;

            return xnaddr;
        }
    }

    // Structure representing a Matchmaking attribute
    //
    public class MatchAttribute : WireData
    {
        [WireInfo(HexString=true)]
        public uint             dwAttributeId;

        // Only one of the next 3 will be present, depending on the type of dwAttributeId

        [WireInfo(Serialize=false, HexString=true)]
        public ulong            qwValue;

        [WireInfo(Serialize=false)]
        public string           strValue;

        [WireInfo(Serialize=false)]
        public byte[]           rgbValue;


        public MatchAttribute()
        {
        }

        public MatchAttribute(uint dwAttributeId, ulong qwValue)
        {
            this.dwAttributeId  = dwAttributeId;
            this.qwValue        = qwValue;
        }

        public MatchAttribute(uint dwAttributeId, double d)
        {
            this.dwAttributeId = dwAttributeId;
            FromDouble(d);
        }

        public MatchAttribute(uint dwAttributeId, float f)
        {
            this.dwAttributeId = dwAttributeId;
            FromSingle(f);
        }

        public MatchAttribute(uint dwAttributeId, string strValue)
        {
            this.dwAttributeId  = dwAttributeId;
            this.strValue       = strValue;
        }

        public MatchAttribute(uint dwAttributeId, byte []rgbValue)
        {
            this.dwAttributeId  = dwAttributeId;
            this.rgbValue       = rgbValue;
        }

        public virtual uint GetSize()
        {
            switch( dwAttributeId & MatchDefs.X_ATTRIBUTE_DATATYPE_MASK )
            {
            case MatchDefs.X_ATTRIBUTE_DATATYPE_INTEGER:
                return 4 + 8;
            case MatchDefs.X_ATTRIBUTE_DATATYPE_STRING:
                return 4 + 2 + (uint) Encoding.UTF8.GetByteCount( strValue ) + 1; // Add a null terminator to the length
            case MatchDefs.X_ATTRIBUTE_DATATYPE_BLOB:
                return 4 + 2 + (uint) rgbValue.Length;
            case MatchDefs.X_ATTRIBUTE_DATATYPE_NULL:
                return 4;
            default:
                throw new XRLException( HResult.XONLINE_E_MATCH_INVALID_ATTRIBUTE_ID, XEvent.Id.XMATCHFD_WARN_GEN, "MatchAttribute: Unknown attribute type=" + dwAttributeId.ToString() );
            }
        }

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            try
            {
                dwAttributeId = (uint)binaryReader.ReadInt32();

                switch( dwAttributeId & MatchDefs.X_ATTRIBUTE_DATATYPE_MASK )
                {
                case MatchDefs.X_ATTRIBUTE_DATATYPE_INTEGER:
                    qwValue = binaryReader.ReadUInt64();
                    break;
                case MatchDefs.X_ATTRIBUTE_DATATYPE_STRING:
                    ushort cbString = binaryReader.ReadUInt16();
                    if( 0 == cbString )
                    {
                        throw new XRLException( HResult.XONLINE_E_MATCH_INVALID_STRING, XEvent.Id.XMATCHFD_WARN_GEN_1, "MatchAttribute: String attribute size is zero" );
                    }
                    else
                    if( MatchDefs.X_MAX_STRING_ATTRIBUTE_LEN + 1 < cbString )
                    {
                        throw new XRLException( HResult.XONLINE_E_MATCH_STRING_TOO_LONG, XEvent.Id.COMMON_CODE_46, "MatchAttribute: String attribute exceeds max length (" + cbString.ToString() + " > " + ( MatchDefs.X_MAX_STRING_ATTRIBUTE_LEN + 1 ).ToString() + ")" );
                    }
                    strValue = Encoding.UTF8.GetString( binaryReader.ReadBytes( cbString - 1 ) ); // Remove the null terminator
                    if( 0 != binaryReader.ReadByte() ) // Consume the null terminator
                    {
                        throw new XRLException( HResult.XONLINE_E_MATCH_INVALID_STRING, XEvent.Id.XMATCHFD_WARN_GEN_2, "MatchAttribute: String attribute is not null terminated" );
                    }
                    break;
                case MatchDefs.X_ATTRIBUTE_DATATYPE_BLOB:
                    ushort cb = binaryReader.ReadUInt16();
                    if( MatchDefs.X_MAX_BLOB_ATTRIBUTE_LEN < cb )
                    {
                        throw new XRLException( HResult.XONLINE_E_MATCH_BLOB_TOO_LONG, XEvent.Id.COMMON_CODE_48, "MatchAttribute: Blob attribute exceeds max length (" + cb.ToString() + " > " + MatchDefs.X_MAX_BLOB_ATTRIBUTE_LEN.ToString() + ")" );
                    }
                    rgbValue = binaryReader.ReadBytes( cb );
                    break;
                case MatchDefs.X_ATTRIBUTE_DATATYPE_NULL:
                    break;
                default:
                    throw new XRLException( HResult.XONLINE_E_MATCH_INVALID_ATTRIBUTE_ID, XEvent.Id.XMATCHFD_WARN_GEN_3, "MatchAttribute: Unknown attribute type=" + dwAttributeId.ToString() );
                }
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_10, 
                    "Reached end of stream trying to read MatchAttribute", e);
            }

            return this;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            binaryWriter.Write(dwAttributeId);

            switch( dwAttributeId & MatchDefs.X_ATTRIBUTE_DATATYPE_MASK )
            {
            case MatchDefs.X_ATTRIBUTE_DATATYPE_INTEGER:
                binaryWriter.Write( qwValue );
                break;
            case MatchDefs.X_ATTRIBUTE_DATATYPE_STRING:
                byte[] rgbString = Encoding.UTF8.GetBytes( strValue );
                binaryWriter.Write( (ushort)( rgbString.Length + 1 ) ); // Add a null terminator to the length
                if(rgbString.Length > 0)
                {
                    binaryWriter.Write( rgbString );
                }
                binaryWriter.Write( (byte) 0 ); // Add a null terminator
                break;
            case MatchDefs.X_ATTRIBUTE_DATATYPE_BLOB:
                binaryWriter.Write( (ushort) rgbValue.Length );
                if(rgbValue.Length > 0)
                {
                    binaryWriter.Write( rgbValue );
                }
                break;
            case MatchDefs.X_ATTRIBUTE_DATATYPE_NULL:
                break;
            default:
                throw new XRLException( HResult.XONLINE_E_MATCH_INVALID_ATTRIBUTE_ID, XEvent.Id.XMATCHFD_WARN_GEN_4, "MatchAttribute: Unknown attribute type=" + dwAttributeId.ToString() );
            }
        }

        public double ToDouble()
        {
            double d = BitConverter.Int64BitsToDouble((long)qwValue);
            return d;
        }

        public float ToSingle()
        {
            float f = BitConverter.ToSingle(BitConverter.GetBytes(qwValue), 0);
            return f;
        }

        public void FromDouble(double d)
        {
           qwValue = (ulong)BitConverter.DoubleToInt64Bits(d);
        }

        public void FromSingle(float f)
        {
            qwValue = (ulong)(uint)BitConverter.ToInt32(BitConverter.GetBytes(f), 0);
        }
    }



    public class MatchAttributeWeighted : MatchAttribute
    {
        // has all the standard attribute fields, plus a weight
        // the weight should come first off the wire -- readstream controls this ordering
        public float             fltWeight = 0;

       public MatchAttributeWeighted()
        {
        }

        public MatchAttributeWeighted(uint dwAttributeId, ulong qwValue, float fltWeight)
        {
            this.dwAttributeId  = dwAttributeId;
            this.qwValue        = qwValue;
            this.fltWeight = fltWeight;
        }

        public MatchAttributeWeighted(uint dwAttributeId, double d, float fltWeight)
        {
            this.dwAttributeId = dwAttributeId;
            FromDouble(d);
            this.fltWeight = fltWeight;
        }

        public MatchAttributeWeighted(uint dwAttributeId, float f, float fltWeight)
        {
            this.dwAttributeId = dwAttributeId;
            FromSingle(f);
            this.fltWeight = fltWeight;
        }

        public MatchAttributeWeighted(uint dwAttributeId, string strValue, float fltWeight)
        {
            this.dwAttributeId  = dwAttributeId;
            this.strValue       = strValue;
            this.fltWeight = fltWeight;
        }

        public MatchAttributeWeighted(uint dwAttributeId, byte []rgbValue, float fltWeight)
        {
            this.dwAttributeId  = dwAttributeId;
            this.rgbValue       = rgbValue;
            this.fltWeight = fltWeight;
        }

        public override uint GetSize()
        {
            switch( dwAttributeId & MatchDefs.X_ATTRIBUTE_DATATYPE_MASK )
            {
            case MatchDefs.X_ATTRIBUTE_DATATYPE_INTEGER:
                return 4 + 8 + 4; // ID + VALUE + WEIGHT
            case MatchDefs.X_ATTRIBUTE_DATATYPE_STRING:
                return 4 + 2 + (uint) Encoding.UTF8.GetByteCount( strValue ) + 1 + 4; // +1 is for null terminator to the length
            case MatchDefs.X_ATTRIBUTE_DATATYPE_BLOB:
                return 4 + 2 + (uint) rgbValue.Length; // ID + 2? + byte array + WEIGHT
            case MatchDefs.X_ATTRIBUTE_DATATYPE_NULL:
                return 4 + 4; // ID + WEIGHT
            default:
                throw new XRLException( HResult.XONLINE_E_MATCH_INVALID_ATTRIBUTE_ID, XEvent.Id.XMATCHFD_WARN_GEN, "MatchAttributeWeighted: Unknown attribute type=" + dwAttributeId.ToString() );
            }
        }

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            try
            {
                this.fltWeight = binaryReader.ReadSingle();
                base.ReadStream(binaryReader);
                return this;
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_10, 
                    "Reached end of stream trying to read MatchAttributeWeighted", e);
            }
        }
        
        public override void WriteStream( BinaryWriter binaryWriter )
        {
            // noone should ever writestream on a weighted attribute
            System.Diagnostics.Debug.Assert(false,"WriteStream not supported for MatchAttributeWeighted.  If you're sending data back to the client, use a non-weighted attr instead.");
            throw new NotSupportedException("WriteStream not supported for MatchAttributeWeighted.  If you're sending data back to the client, use a non-weighted attr instead.");
        }

        public float GetWeight()
        {
            return fltWeight;
        }
    }



    // Structure representing a Matchmaking search result
    //  maps to XMATCH_SEARCHRESULT in xonline.x
    //
    // NOTE: SearchResult's are padded to a 4-byte boundary
    //
    public class SearchResult : WireData
    {
        public uint             dwResultLength;
        [WireInfo(HexString=true)]
        public ulong            qwSessionId;
        public XNADDR           HostAddress;

        [WireInfo(ArraySize=16)]
        public byte[]           rgbKeyExchangeKey;

        public uint             dwPublicOpen;
        public uint             dwPrivateOpen;
        public uint             dwPublicFilled;
        public uint             dwPrivateFilled;
        public uint             dwNumAttributes;

        [WireInfo(SizeParam="dwNumAttributes")]
        public uint[]           rgdwAttrOffsets;

        [WireInfo(SizeParam="dwNumAttributes")]
        public MatchAttribute[] rgAttributes;

        [WireInfo(Serialize=false)]
        public uint             rgbPaddingLen;
        public byte[]           rgbPadding;

        [WireInfo(Serialize=false)]
        public int              attributeIndexOfAffiliateValue = -1;

        [WireInfo(Serialize=false)]
        public int           attributeIndexOfScore = -1;

        [WireInfo(Serialize=false)]
        public int              attributeIndexOfMu = -1;

        [WireInfo(Serialize=false)]
        public int              attributeIndexOfSigma = -1;

        [WireInfo(Serialize=false)]
        public double           drawProbability = -1;

        public void SetDrawProbability(double searcherMu, double searcherSigma)
        {
            if (-1 != attributeIndexOfMu && -1 != attributeIndexOfSigma)
            {
                double resultMu = rgAttributes[attributeIndexOfMu].ToDouble();
                double resultSimga = rgAttributes[attributeIndexOfSigma].ToDouble();

                drawProbability = Math.Exp(
                    -( 
                        ((resultMu - searcherMu) * (resultMu - searcherMu)) +
                        (resultSimga * resultSimga) +
                        (searcherSigma * searcherSigma)
                    ));
            }
        }

        public uint GetBaseSize() { return 84; }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(dwResultLength);
            binaryWriter.Write(qwSessionId);
            HostAddress.WriteStream(binaryWriter);
            binaryWriter.Write(rgbKeyExchangeKey);
            binaryWriter.Write(dwPublicOpen);
            binaryWriter.Write(dwPrivateOpen);
            binaryWriter.Write(dwPublicFilled);
            binaryWriter.Write(dwPrivateFilled);
            binaryWriter.Write(dwNumAttributes);
            for (int i = 0; i < dwNumAttributes; ++i)
            {
                binaryWriter.Write(rgdwAttrOffsets[i]);
            }
            for (int i = 0; i < dwNumAttributes; ++i)
            {
                rgAttributes[i].WriteStream(binaryWriter);
            }
            if (rgbPadding != null)
            {
                binaryWriter.Write(rgbPadding);
            }
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            int padding;
            int start = (int)binaryReader.BaseStream.Position;

            // Invoke WireData functionality
            base.ReadStream(binaryReader);

            // Spool any padding bytes
            padding = (int)dwResultLength - ((int)binaryReader.BaseStream.Position - start);
            binaryReader.ReadBytes(padding);

            return this;
        }
    }

    public class SearchResultDrawProbabilityComparer : IComparer
    {
        public int Compare(object lhs, object rhs)
        {
            SearchResult lhsSearchResult = lhs as SearchResult;
            SearchResult rhsSearchResult = rhs as SearchResult;

            if (null == lhsSearchResult || null == rhsSearchResult)
            {
                throw new ApplicationException("SearchResultDrawProbabilityComparer comparer got a non SearchResult object.");
            }

            // Results should be ordered descending so reverse the usual semantics
            double compare = rhsSearchResult.drawProbability - lhsSearchResult.drawProbability;
            int result = 0;

            if (compare < 0.0)
                result = -1;
            else if (compare > 0.0)
                result = 1;
            else
                result = 0;

            return(result);
        }
    }   // class SearchResultDrawProbabilityComparer


    public class SearchResultScoreComparer : IComparer
    {
        public int Compare(object lhs, object rhs)
        {
            SearchResult lhsSearchResult = lhs as SearchResult;
            SearchResult rhsSearchResult = rhs as SearchResult;

            if (null == lhsSearchResult || null == rhsSearchResult)
            {
                throw new ApplicationException("SearchResultScoreComparer comparer got a non SearchResult object.");
            }

            // Results should be ordered ascending (lower score is better)
            float compare = lhsSearchResult.rgAttributes[lhsSearchResult.attributeIndexOfScore].ToSingle() - rhsSearchResult.rgAttributes[rhsSearchResult.attributeIndexOfScore].ToSingle();
            int result = 0;

            if (compare < 0.0)
                result = -1;
            else if (compare > 0.0)
                result = 1;
            else
                result = 0;

            return(result);
        }
    }   // class SearchResultScoreComparer



    // Structure representing a request to create or update a session
    //  maps to XMATCH_SESSION in xonline.x
    //
    public class MatchSessionMsg : XRLObject2
    {
        public uint             dwMessageLength;
        [WireInfo(HexString=true)]
        public ulong            qwSessionId;
        [WireInfo(HexString=true)]
        public uint             dwTitleId;
        public XNADDR           HostAddress;
        public uint             dwPublicOpen;
        public uint             dwPrivateOpen;
        public uint             dwPublicFilled;
        public uint             dwPrivateFilled;
        public uint             dwNumAttributes;

        [WireInfo(SizeParam="dwNumAttributes")]
        public uint[]           rgdwAttrOffsets;

        [WireInfo(SizeParam="dwNumAttributes")]
        public MatchAttribute[] rgAttributes;

        public override string Xrl { get { return "/xmatch/xmatchhost.srf"; } }
        public uint GetBaseSize() { return 72; }

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            try
            {
                // Log the input buffer
                Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, "WireData Binary Input: ");
                Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, LogBinary(binaryReader.BaseStream));

                dwMessageLength     = binaryReader.ReadUInt32();
                qwSessionId         = binaryReader.ReadUInt64();
                dwTitleId           = binaryReader.ReadUInt32();
                HostAddress         = new XNADDR();
                HostAddress.ReadStream(binaryReader);
                dwPublicOpen        = binaryReader.ReadUInt32();
                dwPrivateOpen       = binaryReader.ReadUInt32();
                dwPublicFilled      = binaryReader.ReadUInt32();
                dwPrivateFilled     = binaryReader.ReadUInt32();
                dwNumAttributes     = binaryReader.ReadUInt32();
                if(dwNumAttributes > MatchDefs.X_MATCH_MAX_TOTAL_SCHEMA_ATTRS)
                {
                    throw new XRLException(
                            HResult.XONLINE_E_MATCH_TOO_MANY_ATTR,
                            XEvent.Id.MATCH_HACK_SESSION_NUM_ATTR,
                            String.Format("MatchSessionMsg.ReadStream: too many attributes {0} > {1}",
                                dwNumAttributes,
                                MatchDefs.X_MATCH_MAX_TOTAL_SCHEMA_ATTRS)
                            );
                }

                rgdwAttrOffsets = new uint[dwNumAttributes];
                for (int i = 0; i < dwNumAttributes; ++i)
                {
                    rgdwAttrOffsets[i] = (uint)binaryReader.ReadInt32();
                }
                rgAttributes = new MatchAttribute[dwNumAttributes];
                for (int i = 0; i < dwNumAttributes; ++i)
                {
                    rgAttributes[i] = new MatchAttribute();
                    rgAttributes[i].ReadStream(binaryReader);
                }

                // Log text representation
                Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, "WireData Text Input: ");
                Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, LogText());

            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.MATCH_HACK_SESSION_END_OF_STREAM, 
                    "Reached end of stream trying to read MatchSessionMsg", e);
            }
            return this;
        }
    }

    // Structure representing a reply to a session creation request
    //  maps to XMATCH_SESSION_INFO in xonline.x
    //
    public class MatchSessionReply : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong            qwSessionId;

        [WireInfo(ArraySize=16)]
        public byte[]           rgbKeyExchangeKey;

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(qwSessionId);
            binaryWriter.Write(rgbKeyExchangeKey);
        }
    }

    // Structure representing a request to delete a session
    //  maps to XMATCH_SESSION_DELETE in xonline.x
    // 
    public class MatchDeleteMsg : XRLObject2
    {
        public uint             dwMessageLength;
        [WireInfo(HexString=true)]
        public ulong            qwSessionId;
        [WireInfo(HexString=true)]
        public uint             dwTitleId;

        public override string Xrl { get { return "/xmatch/xmatchhostdelete.srf"; } }
        public uint GetBaseSize() { return 16; }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                // Log the input buffer
                Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, "WireData Binary Input: ");
                Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, LogBinary(binaryReader.BaseStream));

                dwMessageLength = (uint)binaryReader.ReadInt32();
                qwSessionId = (ulong)binaryReader.ReadInt64();
                dwTitleId = (uint)binaryReader.ReadInt32();

                // Log text representation
                Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, "WireData Text Input: ");
                Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, LogText());
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_12, 
                    "Reached end of stream trying to read MatchDeleteMsg", e);
            }
            return this;
        }
    }

    // Structure representing a search request
    //  maps to XMATCH_SEARCH in xonline.x
    //
    public class MatchSearchMsg : XRLObject2
    {
        public uint             dwMessageLength;
        [WireInfo(HexString=true)]
        public uint             dwTitleId;
        [WireInfo(HexString=true)]
        public uint             dwProcedureIndex;
        public XNADDR           ClientAddress;
        public ushort           wNumUsers;
        [WireInfo(HexString=true)]
        public ushort           wFlags;
        public uint             dwNumParameters;

        [WireInfo(SizeParam="dwNumParameters")]
        public uint[]           rgdwParamOffsets;

        [WireInfo(SizeParam="dwNumParameters")]
        public MatchAttribute[] rgParameters;

        // Spring09 introduces the notion of per-parameter weighting, to allow titles
        // more control over search result ordering.
        [WireInfo(MinSchemaVersion="5.3")]
        public uint             dwNumWeightedParameters = 0;

        [WireInfo(SizeParam="dwNumWeightedParameters", MinSchemaVersion="5.3")]
        public uint[]           rgdwWeightedParamOffsets;

        [WireInfo(SizeParam="dwNumWeightedParameters", MinSchemaVersion="5.3")]
        public MatchAttributeWeighted[] rgWeightedParameters;


        public override string Xrl { get { return "/xmatch/xmatchclient.srf"; } }
        public uint GetBaseSize() { return 56; }

        // MatchSearchMsg uses the default WireData readstream implementation.
    }

    // Structure representing a search reply
    //  maps to XMATCH_SEARCHRESULT_HEADER in xonline.x
    //
    public class MatchSearchReply : XRLObject2
    {
        public uint             dwMessageLength;
        public ushort           wNumSearchResults;
        [WireInfo(HexString=true)]
        public ushort           wFlags;             // Unused, always zero
        [WireInfo(HexString=true)]
        public uint             dwLoggingThreshold; // Unused, always zero

        [WireInfo(SizeParam="wNumSearchResults")]
        public SearchResult[]   rgResults;
        public uint GetBaseSize() { return 12; }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(dwMessageLength);
            binaryWriter.Write(wNumSearchResults);
            binaryWriter.Write(wFlags);
            binaryWriter.Write(dwLoggingThreshold);
            for (int i = 0; i < wNumSearchResults; ++i)
            {
                rgResults[i].WriteStream(binaryWriter);
            }
        }

    }

    // Structure representing a request to split an existing session
    //  maps to XMATCH_SPLIT in xonline.x
    //
    public class MatchSplitMsg : XRLObject2
    {
        public uint             dwMessageLength;
        [WireInfo(HexString=true)]
        public ulong            qwSessionId;
        [WireInfo(HexString=true)]
        public ulong            qwSplitSessionId;
        [WireInfo(HexString=true)]
        public uint             dwTitleId;
        public XNADDR           HostAddress;
        public uint             dwNumAttributes;

        [WireInfo(SizeParam="dwNumAttributes")]
        public uint[]           rgdwAttrOffsets;

        [WireInfo(SizeParam="dwNumAttributes")]
        public MatchAttribute[] rgAttributes;

        public override string Xrl { get { return "/xmatch/xmatchsplit.ashx"; } }
        public uint GetBaseSize() { return 64; }

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            try
            {
                // Log the input buffer
                Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, "WireData Binary Input: ");
                Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, LogBinary(binaryReader.BaseStream));

                dwMessageLength     = binaryReader.ReadUInt32();
                qwSessionId         = binaryReader.ReadUInt64();
                qwSplitSessionId    = binaryReader.ReadUInt64();
                dwTitleId           = binaryReader.ReadUInt32();
                HostAddress         = new XNADDR();
                HostAddress.ReadStream(binaryReader);
                dwNumAttributes     = binaryReader.ReadUInt32();
                if(dwNumAttributes > MatchDefs.X_MATCH_MAX_TOTAL_SCHEMA_ATTRS)
                {
                    throw new XRLException(
                            HResult.XONLINE_E_MATCH_TOO_MANY_ATTR,
                            XEvent.Id.MATCH_HACK_SPLIT_NUM_ATTR,
                            String.Format("MatchSplitMsg.ReadStream: too many attributes {0} > {1}",
                                dwNumAttributes,
                                MatchDefs.X_MATCH_MAX_TOTAL_SCHEMA_ATTRS)
                            );
                }

                rgdwAttrOffsets = new uint[dwNumAttributes];
                for (int i = 0; i < dwNumAttributes; ++i)
                {
                    rgdwAttrOffsets[i] = (uint)binaryReader.ReadInt32();
                }
                rgAttributes = new MatchAttribute[dwNumAttributes];
                for (int i = 0; i < dwNumAttributes; ++i)
                {
                    rgAttributes[i] = new MatchAttribute();
                    rgAttributes[i].ReadStream(binaryReader);
                }

                // Log text representation
                Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, "WireData Text Input: ");
                Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, LogText());
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.MATCH_HACK_SPLIT_END_OF_STREAM, 
                    "Reached end of stream trying to read MatchSplitMsg", e);
            }
            return this;
        }
    }

    // Structure representing a reply to a split a session
    //  maps to a single XMATCH_SEARCHSESSION in xonline.x
    //
    //  We need to work with XRLObject2 but don't want 
    //  SearchResult to extend XRLObject2. On the wire
    //  this is just a search result object.
    //
    public class MatchSplitReply : XRLObject2
    {
        public SearchResult     Session;

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            // Don't write the padding in a split reply since there is only
            // one result and the client doesn't want padding if there's only
            // one and not an array.
            Session.rgbPadding = null;

            Session.WriteStream(binaryWriter);
        }
    }
} // namespace xonline.common.protocol

