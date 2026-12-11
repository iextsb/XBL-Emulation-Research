
// This is a generated file. Please don't modify directly.
//
// This file defines a number of classes which provide a symbolic way to reference instances of configuration
// items (e.g. Interfaces, Settings, etc.). 
//
// It is generated from the private\common\config\configItems.xml file. Please update that file and this
// code will get updated automatically by the build.
//

using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace STF.common.config 
{

  

    public class ReportMessageComponentInfo
    {
        public string VirtualInterface;
        public int ComponentID;

        public ReportMessageComponentInfo( int compID, string virtInterface )
        {
            ComponentID = compID;
            VirtualInterface = virtInterface;
        }
    }

    // Components
    [ComVisible(false)]
    public class Component 
    {
  
        public const string aamodule = "aamodule";
        public const string acceleration = "acceleration";
        public const string ALL = "ALL";
        public const string audit = "audit";
        public const string auditdb = "auditdb";
        public const string authsg = "authsg";
        public const string avatardb = "avatardb";
        public const string catalog = "catalog";
        public const string cleanser = "cleanser";
        public const string compplugins = "compplugins";
        public const string ContentIngestionCatalogDB = "ContentIngestionCatalogDB";
        public const string cron = "cron";
        public const string cronlib = "cronlib";
        public const string download = "download";
        public const string eventsdb = "eventsdb";
        public const string eventservice = "eventservice";
        public const string eventsink = "eventsink";
        public const string eventsysdb = "eventsysdb";
        public const string fastEspMarketplaceSearch = "fastEspMarketplaceSearch";
        public const string fbserver = "fbserver";
        public const string fecatalogdbsearch = "fecatalogdbsearch";
        public const string fecatalogdbxbox = "fecatalogdbxbox";
        public const string fecatalogdbzune = "fecatalogdbzune";
        public const string filterdb = "filterdb";
        public const string finbus = "finbus";
        public const string genealogy = "genealogy";
        public const string kdcsvc = "kdcsvc";
        public const string lbsvr = "lbsvr";
        public const string leet_leetwebcommunity_db = "leet_leetwebcommunity_db";
        public const string Lists = "Lists";
        public const string livecache = "livecache";
        public const string LiveConnectDb = "LiveConnectDb";
        public const string liveinfo = "liveinfo";
        public const string livepxy = "livepxy";
        public const string lspfd = "lspfd";
        public const string marketplacecatalog = "marketplacecatalog";
        public const string messagingfd = "messagingfd";
        public const string mixbetamanagement = "mixbetamanagement";
        public const string mixmatch = "mixmatch";
        public const string mixoffermanagement = "mixoffermanagement";
        public const string mixproductmanagement = "mixproductmanagement";
        public const string mixsettingsmanagement = "mixsettingsmanagement";
        public const string mixstats = "mixstats";
        public const string mixstorage = "mixstorage";
        public const string mixsubscriptionfamily = "mixsubscriptionfamily";
        public const string mixtitlemanagement = "mixtitlemanagement";
        public const string mixtokenmanagement = "mixtokenmanagement";
        public const string msgdb = "msgdb";
        public const string NotificationCache = "NotificationCache";
        public const string npdb = "npdb";
        public const string PresenceCache = "PresenceCache";
        public const string ProfileCache = "ProfileCache";
        public const string profileshimfd = "profileshimfd";
        public const string progressshimfd = "progressshimfd";
        public const string provisioning = "provisioning";
        public const string querydb = "querydb";
        public const string querylib = "querylib";
        public const string ratings = "ratings";
        public const string rawcatalogdb = "rawcatalogdb";
        public const string reportarchivedb = "reportarchivedb";
        public const string reportingdb = "reportingdb";
        public const string reportrealtimedb = "reportrealtimedb";
        public const string reportssisdb = "reportssisdb";
        public const string rosetta = "rosetta";
        public const string rufus = "rufus";
        public const string secdb = "secdb";
        public const string secpdb = "secpdb";
        public const string serialdb = "serialdb";
        public const string sgsvc = "sgsvc";
        public const string SocialCache = "SocialCache";
        public const string sqlns = "sqlns";
        public const string stfd = "stfd";
        public const string storedb = "storedb";
        public const string stringsvr = "stringsvr";
        public const string sts = "sts";
        public const string svctunnel = "svctunnel";
        public const string testfd = "testfd";
        public const string testfdxstsmvc = "testfdxstsmvc";
        public const string testfdxstssoap = "testfdxstssoap";
        public const string testfdxstswcf = "testfdxstswcf";
        public const string testrefl = "testrefl";
        public const string titledb = "titledb";
        public const string tokendb = "tokendb";
        public const string toolsdb = "toolsdb";
        public const string toolsmgmtsrv = "toolsmgmtsrv";
        public const string tteamdb = "tteamdb";
        public const string tuserdb = "tuserdb";
        public const string udpadpt = "udpadpt";
        public const string unknown = "unknown";
        public const string uodb = "uodb";
        public const string usercommercedb = "usercommercedb";
        public const string vortexfd = "vortexfd";
        public const string vortexinh = "vortexinh";
        public const string wcalerts = "wcalerts";
        public const string wcDebugTest = "wcDebugTest";
        public const string wcgeneral = "wcgeneral";
        public const string wcmessaging = "wcmessaging";
        public const string wcmusic = "wcmusic";
        public const string wcpresence = "wcpresence";
        public const string wcProfile = "wcProfile";
        public const string wcquery = "wcquery";
        public const string wcsignature = "wcsignature";
        public const string wcstats = "wcstats";
        public const string wcstorage = "wcstorage";
        public const string wcteams = "wcteams";
        public const string wctoolsmgmt = "wctoolsmgmt";
        public const string wcusers = "wcusers";
        public const string webdb = "webdb";
        public const string websg = "websg";
        public const string xarb = "xarb";
        public const string xarbInh = "xarbInh";
        public const string xbanc = "xbanc";
        public const string xbl4xboxcom = "xbl4xboxcom";
        public const string xblmetadb = "xblmetadb";
        public const string xbltools = "xbltools";
        public const string xbos = "xbos";
        public const string xboxcom_forums_db = "xboxcom_forums_db";
        public const string xcache = "xcache";
        public const string xcbk = "xcbk";
        public const string XConnSrv = "XConnSrv";
        public const string xcrypto = "xcrypto";
        public const string xds = "xds";
        public const string xevents = "xevents";
        public const string xlfsmon = "xlfsmon";
        public const string xmachine = "xmachine";
        public const string xmatch = "xmatch";
        public const string xmatchfd = "xmatchfd";
        public const string xmgmtsrv = "xmgmtsrv";
        public const string XNotiCache = "XNotiCache";
        public const string xpnfd = "xpnfd";
        public const string xqry = "xqry";
        public const string xrlscan = "xrlscan";
        public const string xsig = "xsig";
        public const string xstatsfd = "xstatsfd";
        public const string xsts = "xsts";
        public const string xsuppapi = "xsuppapi";
        public const string xtou = "xtou";
        public const string xuacs = "xuacs";
        public const string xuser = "xuser";
        
        // Two arrays used by the config library to initialize the mapping table between component names
        // and ReportMessage IDs (used by the cleanser service/LogTarget). Add a reportMessageId="[numeric id]" 
        // attribute to a component element in the configItems.xml file to have that component added to this list.
        
        public static string[] ReportMessageComponents = new string[]
        {
  
               "kdcsvc",
               "messagingfd",
               "profileshimfd",
               "progressshimfd",
               "ratings",
               "sgsvc",
               "stringsvr",
               "sts",
               "vortexfd",
               "xbos",
               "xcbk",
               "xmatchfd",
               "xpnfd",
               "xsig",
               "xstatsfd",
               "xuacs",        
        };

        public static ReportMessageComponentInfo[] ReportMessageComponentInfoList = new ReportMessageComponentInfo[]
        {
            
            new ReportMessageComponentInfo(30,"cleanservx"),
            
            new ReportMessageComponentInfo(18,"cleanseriis"),
            
            new ReportMessageComponentInfo(34,"cleanseriis"),
            
            new ReportMessageComponentInfo(35,"cleanseriis"),
            
            new ReportMessageComponentInfo(28,"cleanseriis"),
            
            new ReportMessageComponentInfo(23,"cleanservx"),
            
            new ReportMessageComponentInfo(8,"cleanseriis"),
            
            new ReportMessageComponentInfo(29,"cleanseriis"),
            
            new ReportMessageComponentInfo(32,"cleanservx"),
            
            new ReportMessageComponentInfo(6,"cleanseriis"),
            
            new ReportMessageComponentInfo(5,"cleanseriis"),
            
            new ReportMessageComponentInfo(26,"cleanseriis"),
            
            new ReportMessageComponentInfo(27,"cleanseriis"),
            
            new ReportMessageComponentInfo(13,"cleanseriis"),
            
            new ReportMessageComponentInfo(9,"cleanseriis"),
            
            new ReportMessageComponentInfo(7,"cleanseriis"),
                    
        };
    }

    // Mapping of component name to a friendlier name, if provided.
    [ComVisible(false)]
    public static class FriendlyComponent
    {
        public static string Get(string component)
        {
            string s;
            if (!_Mapping.TryGetValue(component, out s))
            {
                return component;
            }
            return s;
        }

        static FriendlyComponent()
        {
            _Mapping = new Dictionary<string, string>();
            
            _Mapping[Component.aamodule] = @"ActiveAuth Module";
            _Mapping[Component.acceleration] = @"Acceleration Svc";
            _Mapping[Component.authsg] = @"ActiveAuth Gateway FD";
            _Mapping[Component.catalog] = @"Catalog FD";
            _Mapping[Component.cleanser] = @"Cleanser Svc";
            _Mapping[Component.cron] = @"Cron FD";
            _Mapping[Component.eventservice] = @"EventService";
            _Mapping[Component.fastEspMarketplaceSearch] = @"Fast ESP Document Search";
            _Mapping[Component.fbserver] = @"Feedback FD";
            _Mapping[Component.finbus] = @"FinBus Publisher Svc";
            _Mapping[Component.kdcsvc] = @"KDC Svc";
            _Mapping[Component.lbsvr] = @"Leaderboard Svc";
            _Mapping[Component.Lists] = @"Lists FD";
            _Mapping[Component.livecache] = @"Livecache FD";
            _Mapping[Component.liveinfo] = @"LiveInfo FD";
            _Mapping[Component.livepxy] = @"WebCache: LiveProxy";
            _Mapping[Component.lspfd] = @"LSP FD";
            _Mapping[Component.marketplacecatalog] = @"Marketplace Catalog FD";
            _Mapping[Component.messagingfd] = @"Messaging FD";
            _Mapping[Component.mixbetamanagement] = @"Mix Beta Management";
            _Mapping[Component.mixmatch] = @"Mix Match";
            _Mapping[Component.mixoffermanagement] = @"Mix Offer Ingestion";
            _Mapping[Component.mixproductmanagement] = @"Mix Content Ingestion";
            _Mapping[Component.mixsettingsmanagement] = @"Mix Settings Management";
            _Mapping[Component.mixstats] = @"Mix Stats";
            _Mapping[Component.mixstorage] = @"Mix Storage";
            _Mapping[Component.mixsubscriptionfamily] = @"Mix Subscription Family";
            _Mapping[Component.mixtitlemanagement] = @"Mix Title Management";
            _Mapping[Component.mixtokenmanagement] = @"Mix Token Management";
            _Mapping[Component.NotificationCache] = @"Notification Cache Svc";
            _Mapping[Component.PresenceCache] = @"Presence Cache Svc";
            _Mapping[Component.ProfileCache] = @"Profile Cache Svc";
            _Mapping[Component.profileshimfd] = @"Profile Shim FD";
            _Mapping[Component.progressshimfd] = @"Progress Shim FD";
            _Mapping[Component.ratings] = @"Ratings FD";
            _Mapping[Component.sgsvc] = @"Security Gateway Svc";
            _Mapping[Component.SocialCache] = @"Social Cache Server";
            _Mapping[Component.stfd] = @"Storage FD";
            _Mapping[Component.stringsvr] = @"String FD";
            _Mapping[Component.sts] = @"STS FD";
            _Mapping[Component.svctunnel] = @"Svc Tunnel";
            _Mapping[Component.testfd] = @"Test FD";
            _Mapping[Component.testfdxstsmvc] = @"TestFD XSTS MVC";
            _Mapping[Component.testfdxstssoap] = @"TestFD XSTS SOAP";
            _Mapping[Component.testfdxstswcf] = @"TestFD XSTS WCF";
            _Mapping[Component.testrefl] = @"Test Reflector FD";
            _Mapping[Component.toolsmgmtsrv] = @"Toolsmgmt Service";
            _Mapping[Component.udpadpt] = @"UDP Adapter Svc";
            _Mapping[Component.vortexfd] = @"Vortex FD";
            _Mapping[Component.vortexinh] = @"Vortex INH";
            _Mapping[Component.wcalerts] = @"WebCache: Alerts";
            _Mapping[Component.wcDebugTest] = @"WebCache: Test";
            _Mapping[Component.wcgeneral] = @"WebCache: GeneralInfo";
            _Mapping[Component.wcmessaging] = @"WebCache: Messaging";
            _Mapping[Component.wcmusic] = @"WebCache: Music";
            _Mapping[Component.wcpresence] = @"WebCache: Presence";
            _Mapping[Component.wcProfile] = @"WebCache: Profile";
            _Mapping[Component.wcquery] = @"WebCache: Query";
            _Mapping[Component.wcsignature] = @"WebCache: Signature";
            _Mapping[Component.wcstats] = @"WebCache: Stats";
            _Mapping[Component.wcstorage] = @"WebCache: Storage";
            _Mapping[Component.wcteams] = @"WebCache: Teams";
            _Mapping[Component.wctoolsmgmt] = @"WebCache: Toolsmgmt";
            _Mapping[Component.wcusers] = @"WebCache: UserAccount";
            _Mapping[Component.websg] = @"WebSG Svc";
            _Mapping[Component.xarb] = @"Arbitration FD";
            _Mapping[Component.xarbInh] = @"Arbitration Svc";
            _Mapping[Component.xbanc] = @"XBanc Svc";
            _Mapping[Component.xbos] = @"Billing FD";
            _Mapping[Component.xcache] = @"XCache Svc";
            _Mapping[Component.xcbk] = @"Callback FD";
            _Mapping[Component.XConnSrv] = @"Connection Svc";
            _Mapping[Component.xcrypto] = @"XCrypto FD";
            _Mapping[Component.xds] = @"Diagnostics Svc";
            _Mapping[Component.xlfsmon] = @"XLFS Monitor";
            _Mapping[Component.xmachine] = @"XMachine FD";
            _Mapping[Component.xmatchfd] = @"Match FD";
            _Mapping[Component.xmgmtsrv] = @"XMgmt Svc";
            _Mapping[Component.xpnfd] = @"Presence FD";
            _Mapping[Component.xqry] = @"Query FD";
            _Mapping[Component.xsig] = @"Signature FD";
            _Mapping[Component.xstatsfd] = @"Stats FD";
            _Mapping[Component.xsts] = @"XSts FD";
            _Mapping[Component.xsuppapi] = @"Cust Support FD";
            _Mapping[Component.xtou] = @"Terms Of Use FD";
            _Mapping[Component.xuacs] = @"UserAccount FD";
            _Mapping[Component.xuser] = @"XUser FD"; 
        }

        private static Dictionary<string, string> _Mapping;
    }
    
    
    // Interfaces
    [ComVisible(false)]
    public class Interface 
    {
  
        public const string aamodule = "aamodule";
        public const string acceleration = "acceleration";
        public const string alertsApp = "alertsApp";
        public const string alertsInstance = "alertsInstance";
        public const string audit = "audit";
        public const string auditdb = "auditdb";
        public const string authsg = "authsg";
        public const string authsg_int = "authsg_int";
        public const string authsg_ssl = "authsg_ssl";
        public const string avatardb = "avatardb";
        public const string catalog = "catalog";
        public const string catalog_int = "catalog_int";
        public const string cleanser = "cleanser";
        public const string compplugins = "compplugins";
        public const string contentIngestion = "contentIngestion";
        public const string ContentIngestionCatalogDB = "ContentIngestionCatalogDB";
        public const string cron_int = "cron_int";
        public const string cronlib = "cronlib";
        public const string download = "download";
        public const string download_share = "download_share";
        public const string eventsdb = "eventsdb";
        public const string eventservice = "eventservice";
        public const string eventsink = "eventsink";
        public const string eventsysdb = "eventsysdb";
        public const string fastEspMarketplaceSearch = "fastEspMarketplaceSearch";
        public const string fbserver = "fbserver";
        public const string fbserver_int = "fbserver_int";
        public const string fecatalogdbsearch = "fecatalogdbsearch";
        public const string fecatalogdbxbox = "fecatalogdbxbox";
        public const string fecatalogdbzune = "fecatalogdbzune";
        public const string filterdb = "filterdb";
        public const string finbus = "finbus";
        public const string genealogy = "genealogy";
        public const string kdcsvc = "kdcsvc";
        public const string lbsvr = "lbsvr";
        public const string leet_leetwebcommunity_db = "leet_leetwebcommunity_db";
        public const string Lists = "Lists";
        public const string Lists_int = "Lists_int";
        public const string livecache = "livecache";
        public const string LiveConnectDb = "LiveConnectDb";
        public const string liveinfo = "liveinfo";
        public const string liveinfo_int = "liveinfo_int";
        public const string livepxy = "livepxy";
        public const string lspfd = "lspfd";
        public const string lspfd_int = "lspfd_int";
        public const string marketplacecatalog = "marketplacecatalog";
        public const string marketplacecatalog_int = "marketplacecatalog_int";
        public const string mixbetamanagement = "mixbetamanagement";
        public const string mixmatch = "mixmatch";
        public const string mixoffermanagement = "mixoffermanagement";
        public const string mixproductmanagement = "mixproductmanagement";
        public const string mixsettingsmanagement = "mixsettingsmanagement";
        public const string mixstats = "mixstats";
        public const string mixstorage = "mixstorage";
        public const string mixsubscriptionfamily = "mixsubscriptionfamily";
        public const string mixtitlemanagement = "mixtitlemanagement";
        public const string mixtokenmanagement = "mixtokenmanagement";
        public const string msgdb = "msgdb";
        public const string None = "None";
        public const string NotificationCache = "NotificationCache";
        public const string npdb = "npdb";
        public const string olapAchievements = "olapAchievements";
        public const string olapCdbCruxUsage = "olapCdbCruxUsage";
        public const string olapCruxUsage = "olapCruxUsage";
        public const string olapGameUsage = "olapGameUsage";
        public const string olapRealtime = "olapRealtime";
        public const string PresenceCache = "PresenceCache";
        public const string ProfileCache = "ProfileCache";
        public const string profilefd = "profilefd";
        public const string profilefd_int = "profilefd_int";
        public const string progressfd = "progressfd";
        public const string progressfd_int = "progressfd_int";
        public const string provisioning = "provisioning";
        public const string querydb = "querydb";
        public const string querylib = "querylib";
        public const string ratings = "ratings";
        public const string ratings_int = "ratings_int";
        public const string rawcatalogdb = "rawcatalogdb";
        public const string reportarchivedb = "reportarchivedb";
        public const string reportingdb = "reportingdb";
        public const string reportrealtimedb = "reportrealtimedb";
        public const string reportssisdb = "reportssisdb";
        public const string rosetta = "rosetta";
        public const string rufus = "rufus";
        public const string secdb = "secdb";
        public const string secpdb = "secpdb";
        public const string serialdb = "serialdb";
        public const string sgsvc = "sgsvc";
        public const string sgsvc_int = "sgsvc_int";
        public const string SocialCache = "SocialCache";
        public const string stfd_name_resolution = "stfd_name_resolution";
        public const string stfd_name_resolution_int = "stfd_name_resolution_int";
        public const string stfd_storage = "stfd_storage";
        public const string stfd_storage_int = "stfd_storage_int";
        public const string storedb = "storedb";
        public const string stringsvr = "stringsvr";
        public const string stringsvr_int = "stringsvr_int";
        public const string sts = "sts";
        public const string sts_int = "sts_int";
        public const string svctunnel = "svctunnel";
        public const string TagRecycleCronJobs = "TagRecycleCronJobs";
        public const string testfd = "testfd";
        public const string testfd_int = "testfd_int";
        public const string testfdxstsmvc = "testfdxstsmvc";
        public const string testfdxstsmvc_int = "testfdxstsmvc_int";
        public const string testfdxstssoap = "testfdxstssoap";
        public const string testfdxstssoap_int = "testfdxstssoap_int";
        public const string testfdxstswcf = "testfdxstswcf";
        public const string testfdxstswcf_int = "testfdxstswcf_int";
        public const string testrefl = "testrefl";
        public const string testrefl2 = "testrefl2";
        public const string titledb = "titledb";
        public const string tokendb = "tokendb";
        public const string toolsdb = "toolsdb";
        public const string tteamdb = "tteamdb";
        public const string tuserdb = "tuserdb";
        public const string udpadpt = "udpadpt";
        public const string uodb = "uodb";
        public const string usercommercedb = "usercommercedb";
        public const string vortexfd = "vortexfd";
        public const string vortexfd_udp = "vortexfd_udp";
        public const string vortexinh = "vortexinh";
        public const string vortexinh_udp = "vortexinh_udp";
        public const string wcalerts = "wcalerts";
        public const string wcDebugTest = "wcDebugTest";
        public const string wcgeneral = "wcgeneral";
        public const string wcmessaging = "wcmessaging";
        public const string wcmusic = "wcmusic";
        public const string wcpresence = "wcpresence";
        public const string wcprofile = "wcprofile";
        public const string wcquery = "wcquery";
        public const string wcsignature = "wcsignature";
        public const string wcstats = "wcstats";
        public const string wcstorage = "wcstorage";
        public const string wcteams = "wcteams";
        public const string wctoolsmgmt = "wctoolsmgmt";
        public const string wcusers = "wcusers";
        public const string webdb = "webdb";
        public const string websg = "websg";
        public const string websg_int = "websg_int";
        public const string xarb = "xarb";
        public const string xarb_int = "xarb_int";
        public const string xarbInh = "xarbInh";
        public const string xbanc = "xbanc";
        public const string xbl4xboxcom = "xbl4xboxcom";
        public const string xblmetadb = "xblmetadb";
        public const string xbltools = "xbltools";
        public const string xbos_autoupdate = "xbos_autoupdate";
        public const string xbos_base_subscription = "xbos_base_subscription";
        public const string xbos_billing_offering = "xbos_billing_offering";
        public const string xbos_drm = "xbos_drm";
        public const string xbos_drm_int = "xbos_drm_int";
        public const string xbos_int = "xbos_int";
        public const string xboxcom_forums_db = "xboxcom_forums_db";
        public const string xcache = "xcache";
        public const string xcbk = "xcbk";
        public const string XConnSrv = "XConnSrv";
        public const string xcrypto_int = "xcrypto_int";
        public const string xds = "xds";
        public const string xevents = "xevents";
        public const string xmachine = "xmachine";
        public const string xmachine_int = "xmachine_int";
        public const string xmatch = "xmatch";
        public const string xmatchfd = "xmatchfd";
        public const string xmatchfd_int = "xmatchfd_int";
        public const string xmgmtsrv = "xmgmtsrv";
        public const string XNotiCache = "XNotiCache";
        public const string xpnfd_messaging = "xpnfd_messaging";
        public const string xpnfd_messaging_int = "xpnfd_messaging_int";
        public const string xpnfd_presence = "xpnfd_presence";
        public const string xpnfd_presence_int = "xpnfd_presence_int";
        public const string xpnfd_teams = "xpnfd_teams";
        public const string xpnfd_teams_int = "xpnfd_teams_int";
        public const string xqry = "xqry";
        public const string xqry_int = "xqry_int";
        public const string xrlscan = "xrlscan";
        public const string xsig = "xsig";
        public const string xsig_int = "xsig_int";
        public const string xstatsfd = "xstatsfd";
        public const string xstatsfd_int = "xstatsfd_int";
        public const string xsts = "xsts";
        public const string xsts_int = "xsts_int";
        public const string xsuppapi = "xsuppapi";
        public const string xtou = "xtou";
        public const string xtou_int = "xtou_int";
        public const string xuacs = "xuacs";
        public const string xuacs_int = "xuacs_int";
        public const string xuser = "xuser";
        public const string xuser_int = "xuser_int";
    }
    
    // VirtualInterfaces
    [ComVisible(false)]
    public class VirtualInterface 
    {
  
        public const string authsg = "authsg";
        public const string authsg_int = "authsg_int";
        public const string authsg_ssl = "authsg_ssl";
        public const string avatardb = "avatardb";
        public const string catalog = "catalog";
        public const string catalog_int = "catalog_int";
        public const string cleanseriis = "cleanseriis";
        public const string cleanserinh = "cleanserinh";
        public const string cleansersg = "cleansersg";
        public const string cleanservx = "cleanservx";
        public const string contentIngestion = "contentIngestion";
        public const string cron_int = "cron_int";
        public const string download = "download";
        public const string eventservice = "eventservice";
        public const string eventsysdb = "eventsysdb";
        public const string fastEspMarketplaceSearch = "fastEspMarketplaceSearch";
        public const string fbserver = "fbserver";
        public const string fbserver_int = "fbserver_int";
        public const string fecatalogdbsearch = "fecatalogdbsearch";
        public const string fecatalogdbwatcher = "fecatalogdbwatcher";
        public const string fecatalogdbxbox = "fecatalogdbxbox";
        public const string fecatalogdbzune = "fecatalogdbzune";
        public const string kdcsvc = "kdcsvc";
        public const string Lists = "Lists";
        public const string Lists_int = "Lists_int";
        public const string livecache = "livecache";
        public const string liveinfo = "liveinfo";
        public const string liveinfo_int = "liveinfo_int";
        public const string livepxy = "livepxy";
        public const string marketplacecatalog = "marketplacecatalog";
        public const string marketplacecatalog_int = "marketplacecatalog_int";
        public const string mixbetamanagement = "mixbetamanagement";
        public const string mixmatch = "mixmatch";
        public const string mixoffermanagement = "mixoffermanagement";
        public const string mixproductmanagement = "mixproductmanagement";
        public const string mixsettingsmanagement = "mixsettingsmanagement";
        public const string mixstats = "mixstats";
        public const string mixstorage = "mixstorage";
        public const string mixsubscriptionfamily = "mixsubscriptionfamily";
        public const string mixtitlemanagement = "mixtitlemanagement";
        public const string mixtokenmanagement = "mixtokenmanagement";
        public const string msgdb = "msgdb";
        public const string None = "None";
        public const string npdb = "npdb";
        public const string profilefd = "profilefd";
        public const string profilefd_int = "profilefd_int";
        public const string progressfd = "progressfd";
        public const string progressfd_int = "progressfd_int";
        public const string ratings = "ratings";
        public const string ratings_int = "ratings_int";
        public const string secdb = "secdb";
        public const string secpdb = "secpdb";
        public const string sgsvc = "sgsvc";
        public const string SocialCache = "SocialCache";
        public const string stfd_name_resolution = "stfd_name_resolution";
        public const string stfd_name_resolution_int = "stfd_name_resolution_int";
        public const string stfd_storage = "stfd_storage";
        public const string stfd_storage_int = "stfd_storage_int";
        public const string storedb = "storedb";
        public const string stringsvr = "stringsvr";
        public const string stringsvr_int = "stringsvr_int";
        public const string sts = "sts";
        public const string sts_int = "sts_int";
        public const string svctunnel = "svctunnel";
        public const string TagRecycleCronJobs = "TagRecycleCronJobs";
        public const string testfd = "testfd";
        public const string testfd_int = "testfd_int";
        public const string testfdxstsmvc = "testfdxstsmvc";
        public const string testfdxstsmvc_int = "testfdxstsmvc_int";
        public const string testfdxstssoap = "testfdxstssoap";
        public const string testfdxstssoap_int = "testfdxstssoap_int";
        public const string testfdxstswcf = "testfdxstswcf";
        public const string testfdxstswcf_int = "testfdxstswcf_int";
        public const string testrefl = "testrefl";
        public const string testrefl2 = "testrefl2";
        public const string titledb = "titledb";
        public const string tokendb = "tokendb";
        public const string tteamdb = "tteamdb";
        public const string tuserdb = "tuserdb";
        public const string udpadpt = "udpadpt";
        public const string uodb = "uodb";
        public const string usercommercedb = "usercommercedb";
        public const string vortexfd = "vortexfd";
        public const string vortexfd_udp = "vortexfd_udp";
        public const string vortexinh = "vortexinh";
        public const string vortexinh_udp = "vortexinh_udp";
        public const string wcalerts = "wcalerts";
        public const string wcDebugTest = "wcDebugTest";
        public const string wcgeneral = "wcgeneral";
        public const string wcmessaging = "wcmessaging";
        public const string wcmusic = "wcmusic";
        public const string wcpresence = "wcpresence";
        public const string wcprofile = "wcprofile";
        public const string wcquery = "wcquery";
        public const string wcsignature = "wcsignature";
        public const string wcstats = "wcstats";
        public const string wcstorage = "wcstorage";
        public const string wcteams = "wcteams";
        public const string wctoolsmgmt = "wctoolsmgmt";
        public const string wcusers = "wcusers";
        public const string websg = "websg";
        public const string xarb = "xarb";
        public const string xarb_int = "xarb_int";
        public const string xarbInh = "xarbInh";
        public const string xbos_autoupdate = "xbos_autoupdate";
        public const string xbos_base_subscription = "xbos_base_subscription";
        public const string xbos_billing_offering = "xbos_billing_offering";
        public const string xbos_drm = "xbos_drm";
        public const string xbos_drm_int = "xbos_drm_int";
        public const string xbos_int = "xbos_int";
        public const string xcache = "xcache";
        public const string xcbk = "xcbk";
        public const string XConnSrv = "XConnSrv";
        public const string xcrypto_int = "xcrypto_int";
        public const string xds = "xds";
        public const string xmachine = "xmachine";
        public const string xmachine_int = "xmachine_int";
        public const string xmatchfd = "xmatchfd";
        public const string xmatchfd_int = "xmatchfd_int";
        public const string xpnfd_messaging = "xpnfd_messaging";
        public const string xpnfd_messaging_int = "xpnfd_messaging_int";
        public const string xpnfd_presence = "xpnfd_presence";
        public const string xpnfd_presence_int = "xpnfd_presence_int";
        public const string xpnfd_teams = "xpnfd_teams";
        public const string xpnfd_teams_int = "xpnfd_teams_int";
        public const string xqry = "xqry";
        public const string xqry_int = "xqry_int";
        public const string xsig = "xsig";
        public const string xsig_int = "xsig_int";
        public const string xstatsfd = "xstatsfd";
        public const string xstatsfd_int = "xstatsfd_int";
        public const string xsts = "xsts";
        public const string xsts_int = "xsts_int";
        public const string xsuppapi = "xsuppapi";
        public const string xtou = "xtou";
        public const string xtou_int = "xtou_int";
        public const string xuacs = "xuacs";
        public const string xuacs_int = "xuacs_int";
        public const string xuser = "xuser";
        public const string xuser_int = "xuser_int";
  
        // An array used by the HealthRequest HTTPHandler to determine which VirtualInterfaces are valid to 
        // send a health XRL request to. Add a healthCheckEnabled="true" attribute to a virtualInterface
        // element in the configItems.xml file to have that virtualInterface automatically included in this array.
          
        public static string[] VirtualInterfacesWithHealth = new string[]
        {
  
               "authsg",
               "authsg_int",
               "authsg_ssl",
               "catalog",
               "catalog_int",
               "cron_int",
               "eventservice",
               "fbserver",
               "fbserver_int",
               "Lists",
               "Lists_int",
               "livecache",
               "liveinfo",
               "liveinfo_int",
               "livepxy",
               "marketplacecatalog",
               "marketplacecatalog_int",
               "mixsubscriptionfamily",
               "profilefd",
               "profilefd_int",
               "progressfd",
               "progressfd_int",
               "stfd_name_resolution",
               "stfd_name_resolution_int",
               "stfd_storage",
               "stfd_storage_int",
               "stringsvr",
               "stringsvr_int",
               "wcalerts",
               "wcDebugTest",
               "wcgeneral",
               "wcmessaging",
               "wcmusic",
               "wcpresence",
               "wcprofile",
               "wcquery",
               "wcsignature",
               "wcstats",
               "wcstorage",
               "wcteams",
               "wctoolsmgmt",
               "wcusers",
               "xarb",
               "xarb_int",
               "xbos_autoupdate",
               "xbos_base_subscription",
               "xbos_billing_offering",
               "xbos_drm",
               "xbos_drm_int",
               "xbos_int",
               "xcbk",
               "xcrypto_int",
               "xmachine",
               "xmachine_int",
               "xmatchfd",
               "xmatchfd_int",
               "xpnfd_messaging",
               "xpnfd_messaging_int",
               "xpnfd_presence",
               "xpnfd_presence_int",
               "xpnfd_teams",
               "xpnfd_teams_int",
               "xqry",
               "xqry_int",
               "xsig",
               "xsig_int",
               "xstatsfd",
               "xstatsfd_int",
               "xsts",
               "xsts_int",
               "xsuppapi",
               "xtou",
               "xtou_int",
               "xuacs",
               "xuacs_int",
               "xuser",
               "xuser_int",
        };
    }
    
    // Settings
    [ComVisible(false)]
    public class Setting 
    {
  
        public const string aainfo_xbancExpirationInSeconds = "aainfo_xbancExpirationInSeconds";
        public const string aamodule_antidosBanTimeInSeconds = "aamodule_antidosBanTimeInSeconds";
        public const string aamodule_antidosBlockingThreshold = "aamodule_antidosBlockingThreshold";
        public const string aamodule_antidosMaxRecordsToTrack = "aamodule_antidosMaxRecordsToTrack";
        public const string aamodule_antidosThrottlingThreshold = "aamodule_antidosThrottlingThreshold";
        public const string aamodule_antidosTrackingThreshold = "aamodule_antidosTrackingThreshold";
        public const string aamodule_audienceUriMode = "aamodule_audienceUriMode";
        public const string aamodule_certificateRevocationMode = "aamodule_certificateRevocationMode";
        public const string aamodule_certificateValidationMode = "aamodule_certificateValidationMode";
        public const string aamodule_ignoreHost = "aamodule_ignoreHost";
        public const string aamodule_Rps_site = "aamodule_Rps_site";
        public const string aamodule_sts_deviceId_cert_subject_prefix = "aamodule_sts_deviceId_cert_subject_prefix";
        public const string aamodule_suppress_xmgmt_connection = "aamodule_suppress_xmgmt_connection";
        public const string aamodule_useLoadBalancerSslHeaders = "aamodule_useLoadBalancerSslHeaders";
        public const string abch_abserviceUrl = "abch_abserviceUrl";
        public const string abch_allowQueryAtLoginAsQueryAtSignup = "abch_allowQueryAtLoginAsQueryAtSignup";
        public const string abch_applicationId = "abch_applicationId";
        public const string abch_fastFailBlockIntervalSeconds = "abch_fastFailBlockIntervalSeconds";
        public const string abch_fastFailTimeoutThresholdCount = "abch_fastFailTimeoutThresholdCount";
        public const string abch_fastFailTimeoutTimespanSeconds = "abch_fastFailTimeoutTimespanSeconds";
        public const string abch_getMessengerBuddiesTimeoutSeconds = "abch_getMessengerBuddiesTimeoutSeconds";
        public const string abch_getSoapConnectionPoolSize = "abch_getSoapConnectionPoolSize";
        public const string abch_sharingServiceUrl = "abch_sharingServiceUrl";
        public const string acceleration_allocation_page_size = "acceleration_allocation_page_size";
        public const string acceleration_allocation_sizes = "acceleration_allocation_sizes";
        public const string acceleration_context_duration_alert_limit = "acceleration_context_duration_alert_limit";
        public const string acceleration_fastFailBlockIntervalSeconds = "acceleration_fastFailBlockIntervalSeconds";
        public const string acceleration_fastFailTimeoutThresholdCount = "acceleration_fastFailTimeoutThresholdCount";
        public const string acceleration_fastFailTimeoutTimespanSeconds = "acceleration_fastFailTimeoutTimespanSeconds";
        public const string acceleration_heartbeat_interval = "acceleration_heartbeat_interval";
        public const string acceleration_localCacheItemDuration = "acceleration_localCacheItemDuration";
        public const string acceleration_localCacheMaxSize = "acceleration_localCacheMaxSize";
        public const string acceleration_low_water_data_storage_bytes = "acceleration_low_water_data_storage_bytes";
        public const string acceleration_max_key_length = "acceleration_max_key_length";
        public const string acceleration_notificationChangelistSize = "acceleration_notificationChangelistSize";
        public const string acceleration_notificationPollInterval = "acceleration_notificationPollInterval";
        public const string acceleration_numHashtableBuckets = "acceleration_numHashtableBuckets";
        public const string acceleration_record_maintenance_period = "acceleration_record_maintenance_period";
        public const string acceleration_replyTimeout = "acceleration_replyTimeout";
        public const string acceleration_total_data_storage_bytes = "acceleration_total_data_storage_bytes";
        public const string authsg_allowlistheadersincoming = "authsg_allowlistheadersincoming";
        public const string authsg_allowlistheadersoutgoing = "authsg_allowlistheadersoutgoing";
        public const string authsg_sslCertSubject = "authsg_sslCertSubject";
        public const string authsg_timeoutInSeconds = "authsg_timeoutInSeconds";
        public const string authsg_whitelistheaders = "authsg_whitelistheaders";
        public const string bdk_auditEnabled = "bdk_auditEnabled";
        public const string bif_AllowBehaviorInjections = "bif_AllowBehaviorInjections";
        public const string billing_activateTokenTimeout = "billing_activateTokenTimeout";
        public const string billing_activateTokenTimeout_LiveService = "billing_activateTokenTimeout_LiveService";
        public const string billing_activateTokenTimeout_Xbox1 = "billing_activateTokenTimeout_Xbox1";
        public const string billing_addCommentTimeout = "billing_addCommentTimeout";
        public const string billing_addCommentTimeout_LiveService = "billing_addCommentTimeout_LiveService";
        public const string billing_addCommentTimeout_Xbox1 = "billing_addCommentTimeout_Xbox1";
        public const string billing_addPaymentInstrumentTimeout = "billing_addPaymentInstrumentTimeout";
        public const string billing_addPaymentInstrumentTimeout_LiveService = "billing_addPaymentInstrumentTimeout_LiveService";
        public const string billing_addPaymentInstrumentTimeout_Xbox1 = "billing_addPaymentInstrumentTimeout_Xbox1";
        public const string billing_addRoleAssignmentTimeout = "billing_addRoleAssignmentTimeout";
        public const string billing_addRoleAssignmentTimeout_LiveService = "billing_addRoleAssignmentTimeout_LiveService";
        public const string billing_addRoleAssignmentTimeout_Xbox1 = "billing_addRoleAssignmentTimeout_Xbox1";
        public const string billing_addViolationTimeout = "billing_addViolationTimeout";
        public const string billing_addViolationTimeout_LiveService = "billing_addViolationTimeout_LiveService";
        public const string billing_addViolationTimeout_Xbox1 = "billing_addViolationTimeout_Xbox1";
        public const string billing_allowEditorialPurchasesAsZeroPoints = "billing_allowEditorialPurchasesAsZeroPoints";
        public const string billing_allowFakeActivationCode = "billing_allowFakeActivationCode";
        public const string billing_allowInjectedScsErrorInRequest = "billing_allowInjectedScsErrorInRequest";
        public const string billing_allowUrlOverrideInRequest = "billing_allowUrlOverrideInRequest";
        public const string billing_bdkUrl = "billing_bdkUrl";
        public const string billing_calculateTaxTimeout = "billing_calculateTaxTimeout";
        public const string billing_calculateTaxTimeout_LiveService = "billing_calculateTaxTimeout_LiveService";
        public const string billing_calculateTaxTimeout_Xbox1 = "billing_calculateTaxTimeout_Xbox1";
        public const string billing_cancelSubscriptionTimeout = "billing_cancelSubscriptionTimeout";
        public const string billing_cancelSubscriptionTimeout_LiveService = "billing_cancelSubscriptionTimeout_LiveService";
        public const string billing_cancelSubscriptionTimeout_Xbox1 = "billing_cancelSubscriptionTimeout_Xbox1";
        public const string billing_checkProvisioningStatusTimeout = "billing_checkProvisioningStatusTimeout";
        public const string billing_checkProvisioningStatusTimeout_LiveService = "billing_checkProvisioningStatusTimeout_LiveService";
        public const string billing_checkProvisioningStatusTimeout_Xbox1 = "billing_checkProvisioningStatusTimeout_Xbox1";
        public const string billing_closeBalanceTimeout = "billing_closeBalanceTimeout";
        public const string billing_connectionLimit = "billing_connectionLimit";
        public const string billing_connectToBilling = "billing_connectToBilling";
        public const string billing_convertSubscriptionExTimeout = "billing_convertSubscriptionExTimeout";
        public const string billing_convertSubscriptionExTimeout_LiveService = "billing_convertSubscriptionExTimeout_LiveService";
        public const string billing_convertSubscriptionExTimeout_Xbox1 = "billing_convertSubscriptionExTimeout_Xbox1";
        public const string billing_convertSubscriptionTimeout = "billing_convertSubscriptionTimeout";
        public const string billing_convertSubscriptionTimeout_LiveService = "billing_convertSubscriptionTimeout_LiveService";
        public const string billing_convertSubscriptionTimeout_Xbox1 = "billing_convertSubscriptionTimeout_Xbox1";
        public const string billing_createAccountTimeout = "billing_createAccountTimeout";
        public const string billing_createAccountTimeout_LiveService = "billing_createAccountTimeout_LiveService";
        public const string billing_createAccountTimeout_Xbox1 = "billing_createAccountTimeout_Xbox1";
        public const string billing_creditPaymentInstrumentExTimeout = "billing_creditPaymentInstrumentExTimeout";
        public const string billing_creditPaymentInstrumentTimeout = "billing_creditPaymentInstrumentTimeout";
        public const string billing_ctpAllowUrlOverride = "billing_ctpAllowUrlOverride";
        public const string billing_ctpconnectbilling = "billing_ctpconnectbilling";
        public const string billing_ctpJoinSubscriptionTimeoutSeconds = "billing_ctpJoinSubscriptionTimeoutSeconds";
        public const string billing_ctpMigrateAccountTimeoutSeconds = "billing_ctpMigrateAccountTimeoutSeconds";
        public const string billing_ctppurchase_roundboundarymonths = "billing_ctppurchase_roundboundarymonths";
        public const string billing_ctpPurchaseTransactionServiceTimeoutSeconds = "billing_ctpPurchaseTransactionServiceTimeoutSeconds";
        public const string billing_ctpPurchaseTransactionServiceUrl = "billing_ctpPurchaseTransactionServiceUrl";
        public const string billing_ctpTenantName = "billing_ctpTenantName";
        public const string billing_deprovisionServicesTimeout = "billing_deprovisionServicesTimeout";
        public const string billing_deprovisionServicesTimeout_LiveService = "billing_deprovisionServicesTimeout_LiveService";
        public const string billing_deprovisionServicesTimeout_Xbox1 = "billing_deprovisionServicesTimeout_Xbox1";
        public const string billing_familyGoldLimit = "billing_familyGoldLimit";
        public const string billing_getAccountIdFromAdminPUIDTimeout = "billing_getAccountIdFromAdminPUIDTimeout";
        public const string billing_getAccountIdFromAdminPUIDTimeout_LiveService = "billing_getAccountIdFromAdminPUIDTimeout_LiveService";
        public const string billing_getAccountIdFromAdminPUIDTimeout_Xbox1 = "billing_getAccountIdFromAdminPUIDTimeout_Xbox1";
        public const string billing_getAccountInfoTimeout = "billing_getAccountInfoTimeout";
        public const string billing_getAccountInfoTimeout_LiveService = "billing_getAccountInfoTimeout_LiveService";
        public const string billing_getAccountInfoTimeout_Xbox1 = "billing_getAccountInfoTimeout_Xbox1";
        public const string billing_getCommentsTimeout = "billing_getCommentsTimeout";
        public const string billing_getCommentsTimeout_LiveService = "billing_getCommentsTimeout_LiveService";
        public const string billing_getCommentsTimeout_Xbox1 = "billing_getCommentsTimeout_Xbox1";
        public const string billing_getEligibleOfferingsTimeout = "billing_getEligibleOfferingsTimeout";
        public const string billing_getEligibleOfferingsTimeout_LiveService = "billing_getEligibleOfferingsTimeout_LiveService";
        public const string billing_getEligibleOfferingsTimeout_Xbox1 = "billing_getEligibleOfferingsTimeout_Xbox1";
        public const string billing_getKeyTimeout = "billing_getKeyTimeout";
        public const string billing_getKeyTimeout_LiveService = "billing_getKeyTimeout_LiveService";
        public const string billing_getKeyTimeout_Xbox1 = "billing_getKeyTimeout_Xbox1";
        public const string billing_getPartnerConfigurationTimeout = "billing_getPartnerConfigurationTimeout";
        public const string billing_getPartnerConfigurationTimeout_LiveService = "billing_getPartnerConfigurationTimeout_LiveService";
        public const string billing_getPartnerConfigurationTimeout_Xbox1 = "billing_getPartnerConfigurationTimeout_Xbox1";
        public const string billing_getPaymentInstrumentsExTimeout = "billing_getPaymentInstrumentsExTimeout";
        public const string billing_getPaymentInstrumentsExTimeout_LiveService = "billing_getPaymentInstrumentsExTimeout_LiveService";
        public const string billing_getPaymentInstrumentsExTimeout_Xbox1 = "billing_getPaymentInstrumentsExTimeout_Xbox1";
        public const string billing_getPaymentInstrumentsTimeout = "billing_getPaymentInstrumentsTimeout";
        public const string billing_getPaymentInstrumentsTimeout_LiveService = "billing_getPaymentInstrumentsTimeout_LiveService";
        public const string billing_getPaymentInstrumentsTimeout_Xbox1 = "billing_getPaymentInstrumentsTimeout_Xbox1";
        public const string billing_getPermitsForObjectIdTimeout = "billing_getPermitsForObjectIdTimeout";
        public const string billing_getPermitsForObjectIdTimeout_LiveService = "billing_getPermitsForObjectIdTimeout_LiveService";
        public const string billing_getPermitsForObjectIdTimeout_Xbox1 = "billing_getPermitsForObjectIdTimeout_Xbox1";
        public const string billing_getSubscriptionStatusTimeout = "billing_getSubscriptionStatusTimeout";
        public const string billing_getSubscriptionStatusTimeout_LiveService = "billing_getSubscriptionStatusTimeout_LiveService";
        public const string billing_getSubscriptionStatusTimeout_Xbox1 = "billing_getSubscriptionStatusTimeout_Xbox1";
        public const string billing_getSubscriptionsTimeout = "billing_getSubscriptionsTimeout";
        public const string billing_getSubscriptionsTimeout_LiveService = "billing_getSubscriptionsTimeout_LiveService";
        public const string billing_getSubscriptionsTimeout_Xbox1 = "billing_getSubscriptionsTimeout_Xbox1";
        public const string billing_getTokenInfoExTimeout = "billing_getTokenInfoExTimeout";
        public const string billing_getTokenInfoExTimeout_LiveService = "billing_getTokenInfoExTimeout_LiveService";
        public const string billing_getTokenInfoExTimeout_Xbox1 = "billing_getTokenInfoExTimeout_Xbox1";
        public const string billing_initializeCTPWrapper = "billing_initializeCTPWrapper";
        public const string billing_loadTokenInstanceTimeout = "billing_loadTokenInstanceTimeout";
        public const string billing_loadTokenInstanceTimeout_LiveService = "billing_loadTokenInstanceTimeout_LiveService";
        public const string billing_loadTokenInstanceTimeout_Xbox1 = "billing_loadTokenInstanceTimeout_Xbox1";
        public const string billing_maxEditorialPurchasesAsZeroPointsPerMinute = "billing_maxEditorialPurchasesAsZeroPointsPerMinute";
        public const string billing_maxTrialCount = "billing_maxTrialCount";
        public const string billing_migrateOfferTimeout = "billing_migrateOfferTimeout";
        public const string billing_migrateOfferTimeout_LiveService = "billing_migrateOfferTimeout_LiveService";
        public const string billing_migrateOfferTimeout_Xbox1 = "billing_migrateOfferTimeout_Xbox1";
        public const string billing_migrationOfferId = "billing_migrationOfferId";
        public const string billing_newContentWindow = "billing_newContentWindow";
        public const string billing_offsetOrderCommentInfoCommentCode = "billing_offsetOrderCommentInfoCommentCode";
        public const string billing_offsetOrderFinancialReportingCode = "billing_offsetOrderFinancialReportingCode";
        public const string billing_offsetOrderTimeout = "billing_offsetOrderTimeout";
        public const string billing_offsetOrderTimeout_LiveService = "billing_offsetOrderTimeout_LiveService";
        public const string billing_offsetOrderTimeout_Xbox1 = "billing_offsetOrderTimeout_Xbox1";
        public const string billing_provisionServicesTimeout = "billing_provisionServicesTimeout";
        public const string billing_provisionServicesTimeout_LiveService = "billing_provisionServicesTimeout_LiveService";
        public const string billing_provisionServicesTimeout_Xbox1 = "billing_provisionServicesTimeout_Xbox1";
        public const string billing_proxy = "billing_proxy";
        public const string billing_pumpUserBillingInfoQueue = "billing_pumpUserBillingInfoQueue";
        public const string billing_pumpUserBillingInfoQueueInterval = "billing_pumpUserBillingInfoQueueInterval";
        public const string billing_purchaseItemTimeout = "billing_purchaseItemTimeout";
        public const string billing_purchaseItemTimeout_LiveService = "billing_purchaseItemTimeout_LiveService";
        public const string billing_purchaseItemTimeout_Xbox1 = "billing_purchaseItemTimeout_Xbox1";
        public const string billing_purchaseOfferingExTimeout = "billing_purchaseOfferingExTimeout";
        public const string billing_purchaseOfferingExTimeout_LiveService = "billing_purchaseOfferingExTimeout_LiveService";
        public const string billing_purchaseOfferingExTimeout_Xbox1 = "billing_purchaseOfferingExTimeout_Xbox1";
        public const string billing_purchaseOfferingTimeout = "billing_purchaseOfferingTimeout";
        public const string billing_purchaseOfferingTimeout_LiveService = "billing_purchaseOfferingTimeout_LiveService";
        public const string billing_purchaseOfferingTimeout_Xbox1 = "billing_purchaseOfferingTimeout_Xbox1";
        public const string billing_queueUserBillingInfo = "billing_queueUserBillingInfo";
        public const string billing_reinstateSubscriptionTimeout = "billing_reinstateSubscriptionTimeout";
        public const string billing_reinstateSubscriptionTimeout_LiveService = "billing_reinstateSubscriptionTimeout_LiveService";
        public const string billing_reinstateSubscriptionTimeout_Xbox1 = "billing_reinstateSubscriptionTimeout_Xbox1";
        public const string billing_removePaymentInstrumentTimeout = "billing_removePaymentInstrumentTimeout";
        public const string billing_removePaymentInstrumentTimeout_LiveService = "billing_removePaymentInstrumentTimeout_LiveService";
        public const string billing_removePaymentInstrumentTimeout_Xbox1 = "billing_removePaymentInstrumentTimeout_Xbox1";
        public const string billing_removeRoleAssignmentTimeout = "billing_removeRoleAssignmentTimeout";
        public const string billing_removeRoleAssignmentTimeout_LiveService = "billing_removeRoleAssignmentTimeout_LiveService";
        public const string billing_removeRoleAssignmentTimeout_Xbox1 = "billing_removeRoleAssignmentTimeout_Xbox1";
        public const string billing_removeViolationTimeout = "billing_removeViolationTimeout";
        public const string billing_removeViolationTimeout_LiveService = "billing_removeViolationTimeout_LiveService";
        public const string billing_removeViolationTimeout_Xbox1 = "billing_removeViolationTimeout_Xbox1";
        public const string billing_scsSourcePartnerId = "billing_scsSourcePartnerId";
        public const string billing_setPartnerConfigurationTimeout = "billing_setPartnerConfigurationTimeout";
        public const string billing_setPartnerConfigurationTimeout_LiveService = "billing_setPartnerConfigurationTimeout_LiveService";
        public const string billing_setPartnerConfigurationTimeout_Xbox1 = "billing_setPartnerConfigurationTimeout_Xbox1";
        public const string billing_settleBalanceTimeout = "billing_settleBalanceTimeout";
        public const string billing_settleBalanceTimeout_LiveService = "billing_settleBalanceTimeout_LiveService";
        public const string billing_settleBalanceTimeout_Xbox1 = "billing_settleBalanceTimeout_Xbox1";
        public const string billing_stopPaymentsTimeout = "billing_stopPaymentsTimeout";
        public const string billing_submitOrderTimeout = "billing_submitOrderTimeout";
        public const string billing_submitOrderTimeout_LiveService = "billing_submitOrderTimeout_LiveService";
        public const string billing_submitOrderTimeout_Xbox1 = "billing_submitOrderTimeout_Xbox1";
        public const string billing_switchPaymentInstrumentsTimeout = "billing_switchPaymentInstrumentsTimeout";
        public const string billing_switchPaymentInstrumentsTimeout_LiveService = "billing_switchPaymentInstrumentsTimeout_LiveService";
        public const string billing_switchPaymentInstrumentsTimeout_Xbox1 = "billing_switchPaymentInstrumentsTimeout_Xbox1";
        public const string billing_testConnectionTimeout = "billing_testConnectionTimeout";
        public const string billing_testConnectionTimeout_LiveService = "billing_testConnectionTimeout_LiveService";
        public const string billing_testConnectionTimeout_Xbox1 = "billing_testConnectionTimeout_Xbox1";
        public const string billing_timeout = "billing_timeout";
        public const string billing_timeoutBlockInterval = "billing_timeoutBlockInterval";
        public const string billing_transferBalanceTimeout = "billing_transferBalanceTimeout";
        public const string billing_transferBalanceTimeout_LiveService = "billing_transferBalanceTimeout_LiveService";
        public const string billing_transferBalanceTimeout_Xbox1 = "billing_transferBalanceTimeout_Xbox1";
        public const string billing_updateAccountInfoTimeout = "billing_updateAccountInfoTimeout";
        public const string billing_updateAccountInfoTimeout_LiveService = "billing_updateAccountInfoTimeout_LiveService";
        public const string billing_updateAccountInfoTimeout_Xbox1 = "billing_updateAccountInfoTimeout_Xbox1";
        public const string billing_updatePaymentInstrumentInfoTimeout = "billing_updatePaymentInstrumentInfoTimeout";
        public const string billing_updatePaymentInstrumentInfoTimeout_LiveService = "billing_updatePaymentInstrumentInfoTimeout_LiveService";
        public const string billing_updatePaymentInstrumentInfoTimeout_Xbox1 = "billing_updatePaymentInstrumentInfoTimeout_Xbox1";
        public const string billing_updateSubscriptionInfoTimeout = "billing_updateSubscriptionInfoTimeout";
        public const string billing_updateSubscriptionInfoTimeout_LiveService = "billing_updateSubscriptionInfoTimeout_LiveService";
        public const string billing_updateSubscriptionInfoTimeout_Xbox1 = "billing_updateSubscriptionInfoTimeout_Xbox1";
        public const string billing_useCatalogSubscriptionOffers = "billing_useCatalogSubscriptionOffers";
        public const string billing_validateProvisioningDataTimeout = "billing_validateProvisioningDataTimeout";
        public const string billing_validateProvisioningDataTimeout_LiveService = "billing_validateProvisioningDataTimeout_LiveService";
        public const string billing_validateProvisioningDataTimeout_Xbox1 = "billing_validateProvisioningDataTimeout_Xbox1";
        public const string casvc_genericSslIssuerName = "casvc_genericSslIssuerName";
        public const string casvc_oscarIssuerName = "casvc_oscarIssuerName";
        public const string catalog_activeFECatalogDBSearchVirtualInterface = "catalog_activeFECatalogDBSearchVirtualInterface";
        public const string catalog_activeFECatalogDBZuneVirtualInterface = "catalog_activeFECatalogDBZuneVirtualInterface";
        public const string catalog_appMediaTypes = "catalog_appMediaTypes";
        public const string catalog_consumableMediaTypes = "catalog_consumableMediaTypes";
        public const string catalog_editorial_ips0 = "catalog_editorial_ips0";
        public const string catalog_editorial_ips1 = "catalog_editorial_ips1";
        public const string catalog_editorial_ips2 = "catalog_editorial_ips2";
        public const string catalog_editorial_priv0 = "catalog_editorial_priv0";
        public const string catalog_editorial_priv1 = "catalog_editorial_priv1";
        public const string catalog_editorial_priv2 = "catalog_editorial_priv2";
        public const string catalog_editorial_time0 = "catalog_editorial_time0";
        public const string catalog_editorial_time1 = "catalog_editorial_time1";
        public const string catalog_editorial_time2 = "catalog_editorial_time2";
        public const string catalog_gameMediaTypes = "catalog_gameMediaTypes";
        public const string catalog_musicMediaTypes = "catalog_musicMediaTypes";
        public const string catalog_pointsBundleMediaTypes = "catalog_pointsBundleMediaTypes";
        public const string catalog_repurchasableMediaTypes = "catalog_repurchasableMediaTypes";
        public const string catalog_subscriptionMediaTypes = "catalog_subscriptionMediaTypes";
        public const string catalog_videoMediaTypes = "catalog_videoMediaTypes";
        public const string catalogwatcher_azure_connection_string = "catalogwatcher_azure_connection_string";
        public const string catalogwatcher_azure_connection_string_speech = "catalogwatcher_azure_connection_string_speech";
        public const string catalogwatcher_azure_feed_prefix = "catalogwatcher_azure_feed_prefix";
        public const string catalogwatcher_azure_feed_prefix_speech = "catalogwatcher_azure_feed_prefix_speech";
        public const string catalogwatcher_azure_feed_suffix = "catalogwatcher_azure_feed_suffix";
        public const string catalogwatcher_azure_feed_suffix_speech = "catalogwatcher_azure_feed_suffix_speech";
        public const string catalogwatcher_azure_storage_blob_format_date_part = "catalogwatcher_azure_storage_blob_format_date_part";
        public const string catalogwatcher_azure_storage_blob_format_delta = "catalogwatcher_azure_storage_blob_format_delta";
        public const string catalogwatcher_azure_storage_blob_format_delta_speech = "catalogwatcher_azure_storage_blob_format_delta_speech";
        public const string catalogwatcher_azure_storage_blob_format_full = "catalogwatcher_azure_storage_blob_format_full";
        public const string catalogwatcher_azure_storage_blob_format_full_speech = "catalogwatcher_azure_storage_blob_format_full_speech";
        public const string catalogwatcher_azure_storage_container = "catalogwatcher_azure_storage_container";
        public const string catalogwatcher_azure_storage_container_speech = "catalogwatcher_azure_storage_container_speech";
        public const string catalogwatcher_azure_storage_max_documents_per_batch = "catalogwatcher_azure_storage_max_documents_per_batch";
        public const string catalogwatcher_azure_storage_max_documents_per_batch_speech = "catalogwatcher_azure_storage_max_documents_per_batch_speech";
        public const string catalogwatcher_commands_timeout_in_secs = "catalogwatcher_commands_timeout_in_secs";
        public const string catalogwatcher_extractor_timeout_in_secs = "catalogwatcher_extractor_timeout_in_secs";
        public const string catalogwatcher_fast_esp_collection_name = "catalogwatcher_fast_esp_collection_name";
        public const string catalogwatcher_fast_esp_ingestion_port = "catalogwatcher_fast_esp_ingestion_port";
        public const string catalogwatcher_fast_esp_max_document_size = "catalogwatcher_fast_esp_max_document_size";
        public const string catalogwatcher_fast_esp_max_documents_per_batch = "catalogwatcher_fast_esp_max_documents_per_batch";
        public const string catalogwatcher_fast_esp_virtual_collection_name = "catalogwatcher_fast_esp_virtual_collection_name";
        public const string catalogwatcher_fast_wait_for_indexing = "catalogwatcher_fast_wait_for_indexing";
        public const string catalogwatcher_media_extractor_batch_size = "catalogwatcher_media_extractor_batch_size";
        public const string catalogwatcher_media_extractor_version = "catalogwatcher_media_extractor_version";
        public const string catalogwatcher_perform_and_log_validation_on_error = "catalogwatcher_perform_and_log_validation_on_error";
        public const string catalogwatcher_producer_consumer_media_max_queue_size = "catalogwatcher_producer_consumer_media_max_queue_size";
        public const string catalogwatcher_producer_consumer_speech_max_queue_size = "catalogwatcher_producer_consumer_speech_max_queue_size";
        public const string catalogwatcher_producer_consumer_video_max_queue_size = "catalogwatcher_producer_consumer_video_max_queue_size";
        public const string catalogwatcher_speech_extractor_batch_size = "catalogwatcher_speech_extractor_batch_size";
        public const string catalogwatcher_speech_extractor_timeout_in_secs = "catalogwatcher_speech_extractor_timeout_in_secs";
        public const string catalogwatcher_speech_extractor_version = "catalogwatcher_speech_extractor_version";
        public const string catalogwatcher_video_document_builder_firstpartyprovider = "catalogwatcher_video_document_builder_firstpartyprovider";
        public const string catalogwatcher_video_extractor_batch_size = "catalogwatcher_video_extractor_batch_size";
        public const string catalogwatcher_video_extractor_timeout_in_secs = "catalogwatcher_video_extractor_timeout_in_secs";
        public const string clean_clip_delete_window_minute = "clean_clip_delete_window_minute";
        public const string cleanser_clientDeadSec = "cleanser_clientDeadSec";
        public const string cleanser_EtxEventTarget = "cleanser_EtxEventTarget";
        public const string cleanser_fdbQueueMaxFreeEntriesCount = "cleanser_fdbQueueMaxFreeEntriesCount";
        public const string cleanser_fdbReconnectIntervalSec = "cleanser_fdbReconnectIntervalSec";
        public const string cleanser_fdbUpdateIntervalSec = "cleanser_fdbUpdateIntervalSec";
        public const string cleanser_log_target = "cleanser_log_target";
        public const string cleanser_maxQueueLength = "cleanser_maxQueueLength";
        public const string cleanser_maxTcpConnections = "cleanser_maxTcpConnections";
        public const string cleanser_watchDogTimerIntervalSec = "cleanser_watchDogTimerIntervalSec";
        public const string cleanser_workerThreadsPerProcessor = "cleanser_workerThreadsPerProcessor";
        public const string cleanser_XomFileTarget = "cleanser_XomFileTarget";
        public const string community_ownerNotifyCacheExpirySeconds = "community_ownerNotifyCacheExpirySeconds";
        public const string compPlugins_allowClientResultsSubmissions = "compPlugins_allowClientResultsSubmissions";
        public const string compPlugins_allowTimeAdjustment = "compPlugins_allowTimeAdjustment";
        public const string config_cacheRefreshInterval = "config_cacheRefreshInterval";
        public const string config_loadTitleConnectionTimeoutSeconds = "config_loadTitleConnectionTimeoutSeconds";
        public const string config_minEventInterval = "config_minEventInterval";
        public const string cron_deleteCompletedJobs = "cron_deleteCompletedJobs";
        public const string cron_jobCheckInterval = "cron_jobCheckInterval";
        public const string cron_load_job_max_sleep_time_milliseconds = "cron_load_job_max_sleep_time_milliseconds";
        public const string cron_requestThreads = "cron_requestThreads";
        public const string cron_retryInterval = "cron_retryInterval";
        public const string crux_allowTestAddPoints = "crux_allowTestAddPoints";
        public const string crux_allowTestCreateAccount = "crux_allowTestCreateAccount";
        public const string crux_MusicNetAESKeyType = "crux_MusicNetAESKeyType";
        public const string crux_MusicNetAESKeyVer = "crux_MusicNetAESKeyVer";
        public const string crux_MusicNetTokenMagicString = "crux_MusicNetTokenMagicString";
        public const string crux_MusicNetTokenSaltLen = "crux_MusicNetTokenSaltLen";
        public const string crux_passportSiteAddress = "crux_passportSiteAddress";
        public const string crux_useMusicNetForProvisioning = "crux_useMusicNetForProvisioning";
        public const string crux_VODLicenseWindowInMinutes = "crux_VODLicenseWindowInMinutes";
        public const string crypto_serviceKeyType = "crypto_serviceKeyType";
        public const string crypto_serviceKeyVersion = "crypto_serviceKeyVersion";
        public const string CTPPurchase_fastFailMaxThreshold = "CTPPurchase_fastFailMaxThreshold";
        public const string CTPPurchase_fastFailMinThreshold = "CTPPurchase_fastFailMinThreshold";
        public const string CTPPurchase_fastFailThrottling = "CTPPurchase_fastFailThrottling";
        public const string CTPPurchase_fastFailWindow = "CTPPurchase_fastFailWindow";
        public const string dmp_addPromotionalBalanceMaxAttempts = "dmp_addPromotionalBalanceMaxAttempts";
        public const string dmp_addPromotionalBalanceTimeoutSeconds = "dmp_addPromotionalBalanceTimeoutSeconds";
        public const string dmp_allowUrlOverride = "dmp_allowUrlOverride";
        public const string dmp_auditEnabled = "dmp_auditEnabled";
        public const string dmp_autoRegisterUsers = "dmp_autoRegisterUsers";
        public const string dmp_blacklistBlockIntervalSeconds = "dmp_blacklistBlockIntervalSeconds";
        public const string dmp_blacklistTimeoutThresholdCount = "dmp_blacklistTimeoutThresholdCount";
        public const string dmp_blacklistTimeoutTimespanSeconds = "dmp_blacklistTimeoutTimespanSeconds";
        public const string dmp_cancelPurchaseItemMaxAttempts = "dmp_cancelPurchaseItemMaxAttempts";
        public const string dmp_cancelPurchaseItemTimeoutSeconds = "dmp_cancelPurchaseItemTimeoutSeconds";
        public const string dmp_clientCertSubject = "dmp_clientCertSubject";
        public const string Dmp_fastFailMaxThreshold = "Dmp_fastFailMaxThreshold";
        public const string Dmp_fastFailMinThreshold = "Dmp_fastFailMinThreshold";
        public const string Dmp_fastFailWindow = "Dmp_fastFailWindow";
        public const string dmp_getBalanceDetailsMaxAttempts = "dmp_getBalanceDetailsMaxAttempts";
        public const string dmp_getBalanceDetailsTimeoutSeconds = "dmp_getBalanceDetailsTimeoutSeconds";
        public const string dmp_getBalanceMaxAttempts = "dmp_getBalanceMaxAttempts";
        public const string dmp_getBalanceTimeoutSeconds = "dmp_getBalanceTimeoutSeconds";
        public const string dmp_maxAcquisitionTitleLength = "dmp_maxAcquisitionTitleLength";
        public const string dmp_maxItemCategoryLength = "dmp_maxItemCategoryLength";
        public const string dmp_maxItemTitleLength = "dmp_maxItemTitleLength";
        public const string dmp_maxPointsBalance = "dmp_maxPointsBalance";
        public const string dmp_pumpPurchasesQueue = "dmp_pumpPurchasesQueue";
        public const string dmp_pumpRewardsQueue = "dmp_pumpRewardsQueue";
        public const string dmp_purchaseItemMaxAttempts = "dmp_purchaseItemMaxAttempts";
        public const string dmp_purchaseItemTimeoutSeconds = "dmp_purchaseItemTimeoutSeconds";
        public const string dmp_purchaseTransactionConsiderFailedSeconds = "dmp_purchaseTransactionConsiderFailedSeconds";
        public const string dmp_purchaseTransactionExpiredSeconds = "dmp_purchaseTransactionExpiredSeconds";
        public const string dmp_queuePumpIntervalSeconds = "dmp_queuePumpIntervalSeconds";
        public const string dmp_registerUserMaxAttempts = "dmp_registerUserMaxAttempts";
        public const string dmp_registerUserTimeoutSeconds = "dmp_registerUserTimeoutSeconds";
        public const string dmp_rewardTransactionExpiredSeconds = "dmp_rewardTransactionExpiredSeconds";
        public const string dmp_tenantID = "dmp_tenantID";
        public const string dmp_transactionUrl = "dmp_transactionUrl";
        public const string dmp_transferBalanceMaxAttempts = "dmp_transferBalanceMaxAttempts";
        public const string dmp_transferBalanceTimeoutSeconds = "dmp_transferBalanceTimeoutSeconds";
        public const string dmp_transferPointsTimeoutSeconds = "dmp_transferPointsTimeoutSeconds";
        public const string DmpUps_fastFailMaxThreshold = "DmpUps_fastFailMaxThreshold";
        public const string DmpUps_fastFailMinThreshold = "DmpUps_fastFailMinThreshold";
        public const string DmpUps_fastFailWindow = "DmpUps_fastFailWindow";
        public const string download_contentDirectory = "download_contentDirectory";
        public const string etx_default_header_version = "etx_default_header_version";
        public const string eventsink_excludeApps = "eventsink_excludeApps";
        public const string fastEsp_allow_debug_xslt = "fastEsp_allow_debug_xslt";
        public const string fastEsp_persist_connection_in_secs = "fastEsp_persist_connection_in_secs";
        public const string fastEsp_use_result_views = "fastEsp_use_result_views";
        public const string fastfail_bucketCount = "fastfail_bucketCount";
        public const string fastfail_disableThrottling = "fastfail_disableThrottling";
        public const string feapp_completionPortThreads = "feapp_completionPortThreads";
        public const string feapp_workerThreads = "feapp_workerThreads";
        public const string feedback_coeffBias = "feedback_coeffBias";
        public const string feedback_coeffFudgeFactor = "feedback_coeffFudgeFactor";
        public const string feedback_coeffNegativeReview = "feedback_coeffNegativeReview";
        public const string feedback_coeffPositiveReview = "feedback_coeffPositiveReview";
        public const string feedback_coeffRange = "feedback_coeffRange";
        public const string feedback_coeffSlope = "feedback_coeffSlope";
        public const string feedback_maxComplaintType = "feedback_maxComplaintType";
        public const string feedback_maxFeedbackTypes = "feedback_maxFeedbackTypes";
        public const string feedback_maxReviewType = "feedback_maxReviewType";
        public const string feedback_minFeedbackServiceType = "feedback_minFeedbackServiceType";
        public const string feedback_ratingDecayFactor = "feedback_ratingDecayFactor";
        public const string feedback_ratingDecayFloor = "feedback_ratingDecayFloor";
        public const string feedback_reviewIgnoreThreshold = "feedback_reviewIgnoreThreshold";
        public const string finbus_certificateSubject = "finbus_certificateSubject";
        public const string finbus_clientPartnerId = "finbus_clientPartnerId";
        public const string finbus_closeTimeout = "finbus_closeTimeout";
        public const string finbus_endpointAddress = "finbus_endpointAddress";
        public const string finbus_fastFailMaxThreshold = "finbus_fastFailMaxThreshold";
        public const string finbus_fastFailMinThreshold = "finbus_fastFailMinThreshold";
        public const string finbus_fastFailWindow = "finbus_fastFailWindow";
        public const string finbus_getPendingItemsMaxItems = "finbus_getPendingItemsMaxItems";
        public const string finbus_ignoreSslPolicyErrors = "finbus_ignoreSslPolicyErrors";
        public const string finbus_maxActiveRequests = "finbus_maxActiveRequests";
        public const string finbus_maxBufferPoolSize = "finbus_maxBufferPoolSize";
        public const string finbus_maxBufferSize = "finbus_maxBufferSize";
        public const string finbus_maxConnections = "finbus_maxConnections";
        public const string finbus_maxReceivedMessageSize = "finbus_maxReceivedMessageSize";
        public const string finbus_openTimeout = "finbus_openTimeout";
        public const string finbus_pumpQueue = "finbus_pumpQueue";
        public const string finbus_queuePumpIntervalSeconds = "finbus_queuePumpIntervalSeconds";
        public const string finbus_receiveTimeout = "finbus_receiveTimeout";
        public const string finbus_sendTimeout = "finbus_sendTimeout";
        public const string finbus_throttleWaitMilliseconds = "finbus_throttleWaitMilliseconds";
        public const string finbus_transactionConsiderFailureSeconds = "finbus_transactionConsiderFailureSeconds";
        public const string finbus_transactionExpiredSeconds = "finbus_transactionExpiredSeconds";
        public const string fse_bookmarkDaysFloor = "fse_bookmarkDaysFloor";
        public const string fse_bookmarkDaysThreshold = "fse_bookmarkDaysThreshold";
        public const string fse_bookmarkHoursFloor = "fse_bookmarkHoursFloor";
        public const string fse_bookmarkHoursThreshold = "fse_bookmarkHoursThreshold";
        public const string fse_bookmarkMinutesFloor = "fse_bookmarkMinutesFloor";
        public const string fse_bookmarkMinutesThreshold = "fse_bookmarkMinutesThreshold";
        public const string fse_configChange = "fse_configChange";
        public const string fse_reservationSeconds = "fse_reservationSeconds";
        public const string fse_reservationWaitSeconds = "fse_reservationWaitSeconds";
        public const string fse_reservationWaitSecondsMaximum = "fse_reservationWaitSecondsMaximum";
        public const string geofencing_allowAccessOnGeoInfoExceptions = "geofencing_allowAccessOnGeoInfoExceptions";
        public const string geofencing_allowAccessOnGeoInfoNulls = "geofencing_allowAccessOnGeoInfoNulls";
        public const string geofencing_maximumDaysBetweenGeoDbUpdate = "geofencing_maximumDaysBetweenGeoDbUpdate";
        public const string geofencing_offerGeoFencingEnabled = "geofencing_offerGeoFencingEnabled";
        public const string geofencing_pathToGeoDb = "geofencing_pathToGeoDb";
        public const string geofencing_videoGeoFencingEnabled = "geofencing_videoGeoFencingEnabled";
        public const string global_buildVersion = "global_buildVersion";
        public const string global_enableTestApis = "global_enableTestApis";
        public const string global_protocolVersion = "global_protocolVersion";
        public const string healthcheck_executionPeriodInSeconds = "healthcheck_executionPeriodInSeconds";
        public const string kdcsvc_askdc_checkForDos = "kdcsvc_askdc_checkForDos";
        public const string kdcsvc_askdc_DoS_cacheTimeMillis = "kdcsvc_askdc_DoS_cacheTimeMillis";
        public const string kdcsvc_askdc_DoS_numEntries = "kdcsvc_askdc_DoS_numEntries";
        public const string kdcsvc_askdc_DoS_tooSoonTimeMillis = "kdcsvc_askdc_DoS_tooSoonTimeMillis";
        public const string kdcsvc_askdc_DoS2_blockingTime = "kdcsvc_askdc_DoS2_blockingTime";
        public const string kdcsvc_askdc_DoS2_cacheSize = "kdcsvc_askdc_DoS2_cacheSize";
        public const string kdcsvc_askdc_DoS2_enabled = "kdcsvc_askdc_DoS2_enabled";
        public const string kdcsvc_askdc_DoS2_interval = "kdcsvc_askdc_DoS2_interval";
        public const string kdcsvc_askdc_DoS2_maxRequests = "kdcsvc_askdc_DoS2_maxRequests";
        public const string kdcsvc_askdc_echo_enabled = "kdcsvc_askdc_echo_enabled";
        public const string kdcsvc_askdc_echo_lifetimeInSeconds = "kdcsvc_askdc_echo_lifetimeInSeconds";
        public const string kdcsvc_askdc_keyVersion = "kdcsvc_askdc_keyVersion";
        public const string kdcsvc_askdc_machine_allowLegacyKey = "kdcsvc_askdc_machine_allowLegacyKey";
        public const string kdcsvc_askdc_timeSkewSeconds = "kdcsvc_askdc_timeSkewSeconds";
        public const string kdcsvc_core_ATQThreads = "kdcsvc_core_ATQThreads";
        public const string kdcsvc_core_ATQThreadsPerProc = "kdcsvc_core_ATQThreadsPerProc";
        public const string kdcsvc_core_Rps_lifetimeInSeconds = "kdcsvc_core_Rps_lifetimeInSeconds";
        public const string kdcsvc_core_Rps_roamingProfileSite = "kdcsvc_core_Rps_roamingProfileSite";
        public const string kdcsvc_managed_command_timeout = "kdcsvc_managed_command_timeout";
        public const string kdcsvc_xkdc_allowUnknownVersion = "kdcsvc_xkdc_allowUnknownVersion";
        public const string kdcsvc_xkdc_cacheLifeTimeInSeconds = "kdcsvc_xkdc_cacheLifeTimeInSeconds";
        public const string kdcsvc_xkdc_cacheTableSize = "kdcsvc_xkdc_cacheTableSize";
        public const string kdcsvc_xkdc_DoS_checkForDos = "kdcsvc_xkdc_DoS_checkForDos";
        public const string kdcsvc_xkdc_DoS_numEntries = "kdcsvc_xkdc_DoS_numEntries";
        public const string kdcsvc_xkdc_DoS2_blockingTime = "kdcsvc_xkdc_DoS2_blockingTime";
        public const string kdcsvc_xkdc_DoS2_cacheSize = "kdcsvc_xkdc_DoS2_cacheSize";
        public const string kdcsvc_xkdc_DoS2_enabled = "kdcsvc_xkdc_DoS2_enabled";
        public const string kdcsvc_xkdc_DoS2_interval = "kdcsvc_xkdc_DoS2_interval";
        public const string kdcsvc_xkdc_DoS2_maxRequests = "kdcsvc_xkdc_DoS2_maxRequests";
        public const string kdcsvc_xkdc_enableUserMachineTrust = "kdcsvc_xkdc_enableUserMachineTrust";
        public const string kdcsvc_xkdc_enforceClientVersion = "kdcsvc_xkdc_enforceClientVersion";
        public const string kdcsvc_xkdc_hashTableSize = "kdcsvc_xkdc_hashTableSize";
        public const string kdcsvc_xkdc_ignoreDuplicateRequests = "kdcsvc_xkdc_ignoreDuplicateRequests";
        public const string kdcsvc_xkdc_RequestCache_enabled = "kdcsvc_xkdc_RequestCache_enabled";
        public const string kdcsvc_xkdc_RequestCache_lifetimeInSeconds = "kdcsvc_xkdc_RequestCache_lifetimeInSeconds";
        public const string kdcsvc_xkdc_timeSkewSeconds = "kdcsvc_xkdc_timeSkewSeconds";
        public const string kdcsvc_xkdc_userAuthorizationBackwardsCompatibility = "kdcsvc_xkdc_userAuthorizationBackwardsCompatibility";
        public const string kdcsvc_xmacs_acceptDevKits = "kdcsvc_xmacs_acceptDevKits";
        public const string kdcsvc_xmacs_consoleExceptionList = "kdcsvc_xmacs_consoleExceptionList";
        public const string kdcsvc_xmacs_consoleTypeMask = "kdcsvc_xmacs_consoleTypeMask";
        public const string kdcsvc_xmacs_disableDOS = "kdcsvc_xmacs_disableDOS";
        public const string kdcsvc_xmacs_DoS2_blockingTime = "kdcsvc_xmacs_DoS2_blockingTime";
        public const string kdcsvc_xmacs_DoS2_cacheSize = "kdcsvc_xmacs_DoS2_cacheSize";
        public const string kdcsvc_xmacs_DoS2_enabled = "kdcsvc_xmacs_DoS2_enabled";
        public const string kdcsvc_xmacs_DoS2_interval = "kdcsvc_xmacs_DoS2_interval";
        public const string kdcsvc_xmacs_DoS2_maxRequests = "kdcsvc_xmacs_DoS2_maxRequests";
        public const string kdcsvc_xmacs_DOSStage1CacheTimeout = "kdcsvc_xmacs_DOSStage1CacheTimeout";
        public const string kdcsvc_xmacs_DOSStage2CacheTimeout = "kdcsvc_xmacs_DOSStage2CacheTimeout";
        public const string kdcsvc_xmacs_hashListPercentageWarning = "kdcsvc_xmacs_hashListPercentageWarning";
        public const string kdcsvc_xmacs_keyEncryptionKeyVersion = "kdcsvc_xmacs_keyEncryptionKeyVersion";
        public const string kdcsvc_xmacs_LimitedPcTokens = "kdcsvc_xmacs_LimitedPcTokens";
        public const string kdcsvc_xmacs_maxAllowancePerHour = "kdcsvc_xmacs_maxAllowancePerHour";
        public const string kdcsvc_xmacs_nCipherInitTimeoutInSecs = "kdcsvc_xmacs_nCipherInitTimeoutInSecs";
        public const string kdcsvc_xmacs_PUIDBlockSize = "kdcsvc_xmacs_PUIDBlockSize";
        public const string kdcsvc_xmacs_Rps_site = "kdcsvc_xmacs_Rps_site";
        public const string kdcsvc_xmacs_timeSkewSeconds = "kdcsvc_xmacs_timeSkewSeconds";
        public const string kdcsvc_xmacs_use_xcrypto = "kdcsvc_xmacs_use_xcrypto";
        public const string kdcsvc_xmacs_useNCipher = "kdcsvc_xmacs_useNCipher";
        public const string kdcsvc_xmacs_UseTestMasterSigningKey = "kdcsvc_xmacs_UseTestMasterSigningKey";
        public const string kdcsvc_xmacs_UseTestXmacsKey = "kdcsvc_xmacs_UseTestXmacsKey";
        public const string lbsvr_BufferManagerPageSize = "lbsvr_BufferManagerPageSize";
        public const string lbsvr_DatabaseWriteThreads = "lbsvr_DatabaseWriteThreads";
        public const string lbsvr_DbLoadingThreadCount = "lbsvr_DbLoadingThreadCount";
        public const string lbsvr_DbLoadIntervalSeconds = "lbsvr_DbLoadIntervalSeconds";
        public const string lbsvr_DbLoadRetryCount = "lbsvr_DbLoadRetryCount";
        public const string lbsvr_FullNamePagingFile = "lbsvr_FullNamePagingFile";
        public const string lbsvr_IOThreadCount = "lbsvr_IOThreadCount";
        public const string lbsvr_JobResetHour = "lbsvr_JobResetHour";
        public const string lbsvr_MaxCSndBuffer = "lbsvr_MaxCSndBuffer";
        public const string lbsvr_NetHelloTimeout = "lbsvr_NetHelloTimeout";
        public const string lbsvr_NetMaxConnections = "lbsvr_NetMaxConnections";
        public const string lbsvr_PagingFileInitialSize = "lbsvr_PagingFileInitialSize";
        public const string lbsvr_PersisterRetryInterval = "lbsvr_PersisterRetryInterval";
        public const string lbsvr_ReservedPhysicalMemory = "lbsvr_ReservedPhysicalMemory";
        public const string lbsvr_SizeRcvBuffer = "lbsvr_SizeRcvBuffer";
        public const string lbsvr_SizeSndBuffer = "lbsvr_SizeSndBuffer";
        public const string lbsvr_VirtualAllocSize = "lbsvr_VirtualAllocSize";
        public const string leet_webcommunity_db_Enabled = "leet_webcommunity_db_Enabled";
        public const string Lists_ConfigChange = "Lists_ConfigChange";
        public const string Lists_ValidateXmlMode = "Lists_ValidateXmlMode";
        public const string livecache_defaultConnectionLimit = "livecache_defaultConnectionLimit";
        public const string livecache_errorResultTTL = "livecache_errorResultTTL";
        public const string livecache_forwardRetryInterval = "livecache_forwardRetryInterval";
        public const string livecache_lastModified = "livecache_lastModified";
        public const string livecache_maxHeaderCollectionCount = "livecache_maxHeaderCollectionCount";
        public const string livecache_MaxRequestRatePerUser = "livecache_MaxRequestRatePerUser";
        public const string livecache_serviceEnabled = "livecache_serviceEnabled";
        public const string livecache_UserLimitInMinutes = "livecache_UserLimitInMinutes";
        public const string livecache_UserLimitRandMinutes = "livecache_UserLimitRandMinutes";
        public const string livecontent_sites = "livecontent_sites";
        public const string liveinfo_clientconfiglimit = "liveinfo_clientconfiglimit";
        public const string liveoffer_ContentCheckMode = "liveoffer_ContentCheckMode";
        public const string livepxy_forwardHeaders = "livepxy_forwardHeaders";
        public const string livepxy_MasterKeyVersion = "livepxy_MasterKeyVersion";
        public const string livepxy_maxGamerTagLookupsPerRequest = "livepxy_maxGamerTagLookupsPerRequest";
        public const string livepxy_maxPUIDLookupsPerRequest = "livepxy_maxPUIDLookupsPerRequest";
        public const string livepxy_SiteKeyType = "livepxy_SiteKeyType";
        public const string livetitle_allowBaseVersionZero = "livetitle_allowBaseVersionZero";
        public const string locale_AE = "locale_AE";
        public const string locale_AT = "locale_AT";
        public const string locale_AU = "locale_AU";
        public const string locale_BE = "locale_BE";
        public const string locale_BR = "locale_BR";
        public const string locale_CA = "locale_CA";
        public const string locale_CH = "locale_CH";
        public const string locale_CL = "locale_CL";
        public const string locale_CO = "locale_CO";
        public const string locale_CZ = "locale_CZ";
        public const string locale_DE = "locale_DE";
        public const string locale_DK = "locale_DK";
        public const string locale_ES = "locale_ES";
        public const string locale_FI = "locale_FI";
        public const string locale_FR = "locale_FR";
        public const string locale_GB = "locale_GB";
        public const string locale_GR = "locale_GR";
        public const string locale_HK = "locale_HK";
        public const string locale_HU = "locale_HU";
        public const string locale_IE = "locale_IE";
        public const string locale_IT = "locale_IT";
        public const string locale_JP = "locale_JP";
        public const string locale_KR = "locale_KR";
        public const string locale_language1 = "locale_language1";
        public const string locale_language10 = "locale_language10";
        public const string locale_language11 = "locale_language11";
        public const string locale_language12 = "locale_language12";
        public const string locale_language13 = "locale_language13";
        public const string locale_language14 = "locale_language14";
        public const string locale_language15 = "locale_language15";
        public const string locale_language16 = "locale_language16";
        public const string locale_language17 = "locale_language17";
        public const string locale_language18 = "locale_language18";
        public const string locale_language19 = "locale_language19";
        public const string locale_language2 = "locale_language2";
        public const string locale_language20 = "locale_language20";
        public const string locale_language3 = "locale_language3";
        public const string locale_language4 = "locale_language4";
        public const string locale_language5 = "locale_language5";
        public const string locale_language6 = "locale_language6";
        public const string locale_language7 = "locale_language7";
        public const string locale_language8 = "locale_language8";
        public const string locale_language9 = "locale_language9";
        public const string locale_MX = "locale_MX";
        public const string locale_NL = "locale_NL";
        public const string locale_NO = "locale_NO";
        public const string locale_NZ = "locale_NZ";
        public const string locale_PL = "locale_PL";
        public const string locale_PT = "locale_PT";
        public const string locale_RU = "locale_RU";
        public const string locale_SE = "locale_SE";
        public const string locale_SG = "locale_SG";
        public const string locale_TW = "locale_TW";
        public const string locale_US = "locale_US";
        public const string locale_validLocales = "locale_validLocales";
        public const string locale_ZA = "locale_ZA";
        public const string logCollectorModule_badDigestResponseCode = "logCollectorModule_badDigestResponseCode";
        public const string logCollectorModule_returnFixedResponseCodeForAllCalls = "logCollectorModule_returnFixedResponseCodeForAllCalls";
        public const string lspfd_databaseCachingEnabled = "lspfd_databaseCachingEnabled";
        public const string lspfd_fastFailBlockIntervalSeconds = "lspfd_fastFailBlockIntervalSeconds";
        public const string lspfd_fastFailTimeoutThresholdCount = "lspfd_fastFailTimeoutThresholdCount";
        public const string lspfd_fastFailTimeoutTimespanSeconds = "lspfd_fastFailTimeoutTimespanSeconds";
        public const string MasterKey_currentEncryptKeyVersion = "MasterKey_currentEncryptKeyVersion";
        public const string mix_default_LeaderBoardServer = "mix_default_LeaderBoardServer";
        public const string mix_default_MatchServer = "mix_default_MatchServer";
        public const string mix_productMgmt_imageCleanup = "mix_productMgmt_imageCleanup";
        public const string mix_titleMgmt_kdcReloadTimeout = "mix_titleMgmt_kdcReloadTimeout";
        public const string mix_titlemgmt_liveconnectdbhost = "mix_titlemgmt_liveconnectdbhost";
        public const string mix_wcfMaxReceivedMsgSize = "mix_wcfMaxReceivedMsgSize";
        public const string mixsettingsmanagement_etx_vortex_mgmt_timeout_ms = "mixsettingsmanagement_etx_vortex_mgmt_timeout_ms";
        public const string msnrr_allowUrlOverride = "msnrr_allowUrlOverride";
        public const string msnrr_failFastBlockIntervalSeconds = "msnrr_failFastBlockIntervalSeconds";
        public const string msnrr_failFastThresholdCount = "msnrr_failFastThresholdCount";
        public const string msnrr_failFastThresholdIntervalSeconds = "msnrr_failFastThresholdIntervalSeconds";
        public const string msnrr_getRatingAveragesTimeoutSeconds = "msnrr_getRatingAveragesTimeoutSeconds";
        public const string msnrr_getRatingByUserWithAverageTimeoutSeconds = "msnrr_getRatingByUserWithAverageTimeoutSeconds";
        public const string msnrr_ignorefdrequests = "msnrr_ignorefdrequests";
        public const string msnrr_saveRatingTimeoutSeconds = "msnrr_saveRatingTimeoutSeconds";
        public const string msnrr_serviceAggregatorUrl = "msnrr_serviceAggregatorUrl";
        public const string msnrr_serviceSingleRatingUrl = "msnrr_serviceSingleRatingUrl";
        public const string msnrr_testContentType = "msnrr_testContentType";
        public const string msnrr_testUserPuid = "msnrr_testUserPuid";
        public const string musicnet_addSubscriptionOfferTimeoutSeconds = "musicnet_addSubscriptionOfferTimeoutSeconds";
        public const string musicnet_addTrialSubscriptionOfferTimeoutSeconds = "musicnet_addTrialSubscriptionOfferTimeoutSeconds";
        public const string musicnet_allowUrlOverride = "musicnet_allowUrlOverride";
        public const string musicnet_apiMaxRetryAttempts = "musicnet_apiMaxRetryAttempts";
        public const string musicnet_auditEnabled = "musicnet_auditEnabled";
        public const string musicnet_cancelSubscriptionOfferTimeoutSeconds = "musicnet_cancelSubscriptionOfferTimeoutSeconds";
        public const string musicnet_closeAccountTimeoutSeconds = "musicnet_closeAccountTimeoutSeconds";
        public const string musicnet_createAccountTimeoutSeconds = "musicnet_createAccountTimeoutSeconds";
        public const string musicnet_dmpPurchaseGlobalMusicCampaignID = "musicnet_dmpPurchaseGlobalMusicCampaignID";
        public const string musicnet_dmpPurchaseGlobalMusicSKU = "musicnet_dmpPurchaseGlobalMusicSKU";
        public const string musicnet_dmpPurchaseMusicAlbumCategory = "musicnet_dmpPurchaseMusicAlbumCategory";
        public const string musicnet_dmpPurchaseMusicTrackCategory = "musicnet_dmpPurchaseMusicTrackCategory";
        public const string musicnet_dmpPurchaseTitleArtistFormatString = "musicnet_dmpPurchaseTitleArtistFormatString";
        public const string musicnet_downgradeSubscriptionOfferTimeoutSeconds = "musicnet_downgradeSubscriptionOfferTimeoutSeconds";
        public const string musicnet_endTrialSubscriptionOfferTimeoutSeconds = "musicnet_endTrialSubscriptionOfferTimeoutSeconds";
        public const string musicnet_failFastBlockIntervalSeconds = "musicnet_failFastBlockIntervalSeconds";
        public const string musicnet_failFastThresholdCount = "musicnet_failFastThresholdCount";
        public const string musicnet_failFastThresholdIntervalSeconds = "musicnet_failFastThresholdIntervalSeconds";
        public const string musicnet_getServiceConfigurationTimeoutSeconds = "musicnet_getServiceConfigurationTimeoutSeconds";
        public const string musicnet_getServiceConfigurationUrl = "musicnet_getServiceConfigurationUrl";
        public const string musicnet_offerIdMusicNetSkuOverrides = "musicnet_offerIdMusicNetSkuOverrides";
        public const string musicnet_pumpPurchasesQueue = "musicnet_pumpPurchasesQueue";
        public const string musicnet_purchaseAssetsTimeoutSeconds = "musicnet_purchaseAssetsTimeoutSeconds";
        public const string musicnet_purchaseTransactionConsiderFailedSeconds = "musicnet_purchaseTransactionConsiderFailedSeconds";
        public const string musicnet_purchaseTransactionExpiredSeconds = "musicnet_purchaseTransactionExpiredSeconds";
        public const string musicnet_queuePumpIntervalSeconds = "musicnet_queuePumpIntervalSeconds";
        public const string musicnet_resumeAccountTimeoutSeconds = "musicnet_resumeAccountTimeoutSeconds";
        public const string musicnet_retailerID = "musicnet_retailerID";
        public const string musicnet_subscriptionSku = "musicnet_subscriptionSku";
        public const string musicnet_suspendAccountTimeoutSeconds = "musicnet_suspendAccountTimeoutSeconds";
        public const string musicnet_transferPurchaseDBEntitlementsTimeoutSeconds = "musicnet_transferPurchaseDBEntitlementsTimeoutSeconds";
        public const string musicnet_trialSubscriptionSku = "musicnet_trialSubscriptionSku";
        public const string musicnet_upgradeSubscriptionOfferTimeoutSeconds = "musicnet_upgradeSubscriptionOfferTimeoutSeconds";
        public const string nameResolver_ruleExpirationHours = "nameResolver_ruleExpirationHours";
        public const string NotificationCache_fastFailBlockIntervalSeconds = "NotificationCache_fastFailBlockIntervalSeconds";
        public const string NotificationCache_fastFailTimeoutThresholdCount = "NotificationCache_fastFailTimeoutThresholdCount";
        public const string NotificationCache_fastFailTimeoutTimespanSeconds = "NotificationCache_fastFailTimeoutTimespanSeconds";
        public const string NotificationCache_replyTimeout = "NotificationCache_replyTimeout";
        public const string offer_cacheTimeSeconds = "offer_cacheTimeSeconds";
        public const string partnermgr_webCaches = "partnermgr_webCaches";
        public const string passport_blacklistBlockIntervalSeconds = "passport_blacklistBlockIntervalSeconds";
        public const string passport_blacklistTimeoutThresholdCount = "passport_blacklistTimeoutThresholdCount";
        public const string passport_blacklistTimeoutTimespanSeconds = "passport_blacklistTimeoutTimespanSeconds";
        public const string passport_clientCertName = "passport_clientCertName";
        public const string passport_fakeService = "passport_fakeService";
        public const string passport_partnerCallTimeoutSeconds = "passport_partnerCallTimeoutSeconds";
        public const string passport_partnerUrl = "passport_partnerUrl";
        public const string passport_publicKeyCert = "passport_publicKeyCert";
        public const string passport_publicKeyCertUrl = "passport_publicKeyCertUrl";
        public const string passport_siteAddress = "passport_siteAddress";
        public const string passport_siteAddressMsn = "passport_siteAddressMsn";
        public const string passport_siteId = "passport_siteId";
        public const string passport_sitePolicy = "passport_sitePolicy";
        public const string passport_sitePolicyMsn = "passport_sitePolicyMsn";
        public const string PassportCreation_fastFailMaxThreshold = "PassportCreation_fastFailMaxThreshold";
        public const string PassportCreation_fastFailMinThreshold = "PassportCreation_fastFailMinThreshold";
        public const string PassportCreation_fastFailWindow = "PassportCreation_fastFailWindow";
        public const string PassportCredentials_fastFailMaxThreshold = "PassportCredentials_fastFailMaxThreshold";
        public const string PassportCredentials_fastFailMinThreshold = "PassportCredentials_fastFailMinThreshold";
        public const string PassportCredentials_fastFailWindow = "PassportCredentials_fastFailWindow";
        public const string PassportLogin_fastFailMaxThreshold = "PassportLogin_fastFailMaxThreshold";
        public const string PassportLogin_fastFailMinThreshold = "PassportLogin_fastFailMinThreshold";
        public const string PassportLogin_fastFailWindow = "PassportLogin_fastFailWindow";
        public const string presence_AffiliatesAvoidingMeListSize = "presence_AffiliatesAvoidingMeListSize";
        public const string presence_AffiliatesCompletedGameListSize = "presence_AffiliatesCompletedGameListSize";
        public const string presence_AffiliatesEncounteredListSize = "presence_AffiliatesEncounteredListSize";
        public const string presence_AffiliatesFavoritesListSize = "presence_AffiliatesFavoritesListSize";
        public const string presence_AffiliatesNegativeFeedbackListSize = "presence_AffiliatesNegativeFeedbackListSize";
        public const string presence_AffiliatesPositiveFeedbackListSize = "presence_AffiliatesPositiveFeedbackListSize";
        public const string presence_BucketReloadDelay = "presence_BucketReloadDelay";
        public const string presence_ConcurrentSQLThreads = "presence_ConcurrentSQLThreads";
        public const string presence_ContextDurationAlertLimit = "presence_ContextDurationAlertLimit";
        public const string presence_DeadSgOnFailedQVal = "presence_DeadSgOnFailedQVal";
        public const string presence_EnableRichPresence = "presence_EnableRichPresence";
        public const string presence_ExpirationCheckInterval = "presence_ExpirationCheckInterval";
        public const string presence_HeartbeatDelay = "presence_HeartbeatDelay";
        public const string presence_IdleQValsCheck = "presence_IdleQValsCheck";
        public const string presence_MaxFriends = "presence_MaxFriends";
        public const string presence_MaxNumPoolBuffers = "presence_MaxNumPoolBuffers";
        public const string presence_MaxPresenceUsers = "presence_MaxPresenceUsers";
        public const string presence_MaxQValsPerHeartbeat = "presence_MaxQValsPerHeartbeat";
        public const string presence_MaxRichPresenceBytes = "presence_MaxRichPresenceBytes";
        public const string presence_MessageTimeout = "presence_MessageTimeout";
        public const string presence_MessageTypeExpiration = "presence_MessageTypeExpiration";
        public const string presence_MessagingDailyRecipients = "presence_MessagingDailyRecipients";
        public const string presence_MessagingDailySends = "presence_MessagingDailySends";
        public const string presence_NumSQLThreads = "presence_NumSQLThreads";
        public const string presence_PeerPort = "presence_PeerPort";
        public const string presence_PoolBufferSize = "presence_PoolBufferSize";
        public const string presence_PresUserCleanupDelay = "presence_PresUserCleanupDelay";
        public const string presence_pubsubEventTimeout = "presence_pubsubEventTimeout";
        public const string presence_pubsubEventUrl = "presence_pubsubEventUrl";
        public const string presence_pubsubNotificationEnabled = "presence_pubsubNotificationEnabled";
        public const string presence_QueryAffiliatesOkToPeerSubscribe = "presence_QueryAffiliatesOkToPeerSubscribe";
        public const string presence_QValRetryDelays = "presence_QValRetryDelays";
        public const string presence_RichPresenceDebug = "presence_RichPresenceDebug";
        public const string presence_SGIndexSize = "presence_SGIndexSize";
        public const string presence_SGQValRecvPort = "presence_SGQValRecvPort";
        public const string presence_SGQValSendPort = "presence_SGQValSendPort";
        public const string presence_StartNumPoolBuffers = "presence_StartNumPoolBuffers";
        public const string presence_StateBitsNotifyWhitelist = "presence_StateBitsNotifyWhitelist";
        public const string presence_StoreStateInVelocity = "presence_StoreStateInVelocity";
        public const string presence_UserIndexSize = "presence_UserIndexSize";
        public const string presence_ValidMessageTypes = "presence_ValidMessageTypes";
        public const string presence_WebUserTimeout = "presence_WebUserTimeout";
        public const string presence_WelcomeToNewConsoleMessage = "presence_WelcomeToNewConsoleMessage";
        public const string presence_WelcomeToXboxLiveMessage = "presence_WelcomeToXboxLiveMessage";
        public const string presence_XBoxIndexSize = "presence_XBoxIndexSize";
        public const string presence_XonWatchIPs = "presence_XonWatchIPs";
        public const string PresenceCache_fastFailBlockIntervalSeconds = "PresenceCache_fastFailBlockIntervalSeconds";
        public const string PresenceCache_fastFailTimeoutThresholdCount = "PresenceCache_fastFailTimeoutThresholdCount";
        public const string PresenceCache_fastFailTimeoutTimespanSeconds = "PresenceCache_fastFailTimeoutTimespanSeconds";
        public const string PresenceCache_replyTimeout = "PresenceCache_replyTimeout";
        public const string presenceFD_NumPoolThreads = "presenceFD_NumPoolThreads";
        public const string presenceWidget_friendsCacheExpirationSeconds = "presenceWidget_friendsCacheExpirationSeconds";
        public const string ProfileCache_fastFailBlockIntervalSeconds = "ProfileCache_fastFailBlockIntervalSeconds";
        public const string ProfileCache_fastFailTimeoutThresholdCount = "ProfileCache_fastFailTimeoutThresholdCount";
        public const string ProfileCache_fastFailTimeoutTimespanSeconds = "ProfileCache_fastFailTimeoutTimespanSeconds";
        public const string ProfileCache_replyTimeout = "ProfileCache_replyTimeout";
        public const string PubSubEvent_fastFailBlockIntervalSeconds = "PubSubEvent_fastFailBlockIntervalSeconds";
        public const string PubSubEvent_fastFailTimeoutThresholdCount = "PubSubEvent_fastFailTimeoutThresholdCount";
        public const string PubSubEvent_fastFailTimeoutTimespanSeconds = "PubSubEvent_fastFailTimeoutTimespanSeconds";
        public const string puidmgr_blockSize = "puidmgr_blockSize";
        public const string puidmgr_bucketCount = "puidmgr_bucketCount";
        public const string puidmgr_userPuidBucket = "puidmgr_userPuidBucket";
        public const string query_enableTitleLog = "query_enableTitleLog";
        public const string query_LspBackcompTitles = "query_LspBackcompTitles";
        public const string querylib_trustUpdates = "querylib_trustUpdates";
        public const string ratings_aggregate_use_ventura = "ratings_aggregate_use_ventura";
        public const string ratings_aggregate_ventura_listIdRegex = "ratings_aggregate_ventura_listIdRegex";
        public const string ratings_contenttype_mapping = "ratings_contenttype_mapping";
        public const string ratings_max_allowable_reviewcount = "ratings_max_allowable_reviewcount";
        public const string ratings_use_msnrr = "ratings_use_msnrr";
        public const string ratings_use_ventura = "ratings_use_ventura";
        public const string reporting_DeleteRoot = "reporting_DeleteRoot";
        public const string reporting_DistributionDataFileGrowth = "reporting_DistributionDataFileGrowth";
        public const string reporting_DistributionDataFileSize = "reporting_DistributionDataFileSize";
        public const string reporting_DistributionDBName = "reporting_DistributionDBName";
        public const string reporting_DistributionLogFileGrowth = "reporting_DistributionLogFileGrowth";
        public const string reporting_DistributionLogFileSize = "reporting_DistributionLogFileSize";
        public const string reporting_DistributionMaxHistoryRetention = "reporting_DistributionMaxHistoryRetention";
        public const string reporting_DistributionMaxRetention = "reporting_DistributionMaxRetention";
        public const string reporting_ReplicationShare = "reporting_ReplicationShare";
        public const string reporting_RSUtilPath = "reporting_RSUtilPath";
        public const string reporting_SSISUseReplica = "reporting_SSISUseReplica";
        public const string reporting_WMISCertSubject = "reporting_WMISCertSubject";
        public const string reporting_WMISDBDrop = "reporting_WMISDBDrop";
        public const string reporting_WMISDBUrl = "reporting_WMISDBUrl";
        public const string scs_blacklistBlockIntervalSeconds = "scs_blacklistBlockIntervalSeconds";
        public const string scs_blacklistTimeoutThresholdCount = "scs_blacklistTimeoutThresholdCount";
        public const string scs_blacklistTimeoutTimespanSeconds = "scs_blacklistTimeoutTimespanSeconds";
        public const string scs_pumpPurchaseItemQueue = "scs_pumpPurchaseItemQueue";
        public const string scs_purchaseItemTransactionConsiderFailedSeconds = "scs_purchaseItemTransactionConsiderFailedSeconds";
        public const string scs_purchaseItemTransactionExpiredSeconds = "scs_purchaseItemTransactionExpiredSeconds";
        public const string scs_queuePumpIntervalSeconds = "scs_queuePumpIntervalSeconds";
        public const string SCSCreditCard_fastFailMaxThreshold = "SCSCreditCard_fastFailMaxThreshold";
        public const string SCSCreditCard_fastFailMinThreshold = "SCSCreditCard_fastFailMinThreshold";
        public const string SCSCreditCard_fastFailWindow = "SCSCreditCard_fastFailWindow";
        public const string SCSNonCreditCard_fastFailMaxThreshold = "SCSNonCreditCard_fastFailMaxThreshold";
        public const string SCSNonCreditCard_fastFailMinThreshold = "SCSNonCreditCard_fastFailMinThreshold";
        public const string SCSNonCreditCard_fastFailWindow = "SCSNonCreditCard_fastFailWindow";
        public const string setup_approot = "setup_approot";
        public const string setup_logroot = "setup_logroot";
        public const string setup_secureUNC = "setup_secureUNC";
        public const string setup_sqldbroot = "setup_sqldbroot";
        public const string setup_sqlftroot = "setup_sqlftroot";
        public const string setup_sqllogroot = "setup_sqllogroot";
        public const string sg_AesMinClientVersionPc = "sg_AesMinClientVersionPc";
        public const string sg_AesMinClientVersionXbox360 = "sg_AesMinClientVersionXbox360";
        public const string sg_AesProtocolEnabled = "sg_AesProtocolEnabled";
        public const string sg_ArpNegativeTimeoutInSeconds = "sg_ArpNegativeTimeoutInSeconds";
        public const string sg_ArpPositiveTimeoutInSeconds = "sg_ArpPositiveTimeoutInSeconds";
        public const string sg_ArpRequestRetries = "sg_ArpRequestRetries";
        public const string sg_ArpRexmitTimeoutInSeconds = "sg_ArpRexmitTimeoutInSeconds";
        public const string sg_BlockLimit = "sg_BlockLimit";
        public const string sg_ChalHeartbeatTimeoutInSeconds = "sg_ChalHeartbeatTimeoutInSeconds";
        public const string sg_ClientHistoryLimit = "sg_ClientHistoryLimit";
        public const string sg_ClientLimit = "sg_ClientLimit";
        public const string sg_ClientPortLimit = "sg_ClientPortLimit";
        public const string sg_ConnectionServerPortLimit = "sg_ConnectionServerPortLimit";
        public const string sg_DesKeySize = "sg_DesKeySize";
        public const string sg_DhInfoCacheSize = "sg_DhInfoCacheSize";
        public const string sg_DhLimitHysteresisInMs = "sg_DhLimitHysteresisInMs";
        public const string sg_DhLimitOpsPerSec = "sg_DhLimitOpsPerSec";
        public const string sg_DnsRefreshFailureIntervalInSeconds = "sg_DnsRefreshFailureIntervalInSeconds";
        public const string sg_DnsRefreshIntervalInMinutes = "sg_DnsRefreshIntervalInMinutes";
        public const string sg_DvdChalShiftIntervalInSeconds = "sg_DvdChalShiftIntervalInSeconds";
        public const string sg_EnableChallengeResponse = "sg_EnableChallengeResponse";
        public const string sg_EnableConnectionServices = "sg_EnableConnectionServices";
        public const string sg_HashTableOverheadInPercent = "sg_HashTableOverheadInPercent";
        public const string sg_IpHdrTos = "sg_IpHdrTos";
        public const string sg_IpHdrTtl = "sg_IpHdrTtl";
        public const string sg_KerberosApReqDeltaInMinutes = "sg_KerberosApReqDeltaInMinutes";
        public const string sg_KeyExBlockIntervalInSeconds = "sg_KeyExBlockIntervalInSeconds";
        public const string sg_KeyExDontSendIcmp = "sg_KeyExDontSendIcmp";
        public const string sg_KeyExIcmpVip = "sg_KeyExIcmpVip";
        public const string sg_KeyExMinRetryInMs = "sg_KeyExMinRetryInMs";
        public const string sg_KeyExXbToSgInitMinSize = "sg_KeyExXbToSgInitMinSize";
        public const string sg_LogClientUpdates = "sg_LogClientUpdates";
        public const string sg_LuaStateTableSize = "sg_LuaStateTableSize";
        public const string sg_NatDetectionDisconnectInSeconds = "sg_NatDetectionDisconnectInSeconds";
        public const string sg_NotifyBatchIntervalInSeconds = "sg_NotifyBatchIntervalInSeconds";
        public const string sg_PacketPool = "sg_PacketPool";
        public const string sg_PacketPoolMax = "sg_PacketPoolMax";
        public const string sg_ProcessorQuantum = "sg_ProcessorQuantum";
        public const string sg_SgToXbChallengePeriodInSeconds = "sg_SgToXbChallengePeriodInSeconds";
        public const string sg_SgToXbKeyExTimeoutInSeconds = "sg_SgToXbKeyExTimeoutInSeconds";
        public const string sg_SgToXbPulseTimeoutInSeconds = "sg_SgToXbPulseTimeoutInSeconds";
        public const string sg_SgToXbScanFrequencyInSeconds = "sg_SgToXbScanFrequencyInSeconds";
        public const string sg_SgToXbTimeoutInSeconds = "sg_SgToXbTimeoutInSeconds";
        public const string sg_ShareDatacenterNicWithWindows = "sg_ShareDatacenterNicWithWindows";
        public const string sg_ShareInternetNicWithWindows = "sg_ShareInternetNicWithWindows";
        public const string sg_SpiFlow = "sg_SpiFlow";
        public const string sg_SpiFlowDataLimit = "sg_SpiFlowDataLimit";
        public const string sg_SpiWatchdogTimeoutInSeconds = "sg_SpiWatchdogTimeoutInSeconds";
        public const string sg_StatsConfidenceLimitInClients = "sg_StatsConfidenceLimitInClients";
        public const string sg_StatsDisconnectSigmaInterval = "sg_StatsDisconnectSigmaInterval";
        public const string sg_StatsHistoryInMs = "sg_StatsHistoryInMs";
        public const string sg_StatsPenaltyTimeInSeconds = "sg_StatsPenaltyTimeInSeconds";
        public const string sg_StatsRefreshFrequencyInSeconds = "sg_StatsRefreshFrequencyInSeconds";
        public const string sg_StatsReportIntervalInSeconds = "sg_StatsReportIntervalInSeconds";
        public const string sg_StatsWarningSigmaInterval = "sg_StatsWarningSigmaInterval";
        public const string sg_WiretapTimeoutInMinutes = "sg_WiretapTimeoutInMinutes";
        public const string sg_XbToSgChallengeAckInSeconds = "sg_XbToSgChallengeAckInSeconds";
        public const string sg_XbToSgChallengeTimeoutInSeconds = "sg_XbToSgChallengeTimeoutInSeconds";
        public const string sg_XbToSgPulseTimeoutInSeconds = "sg_XbToSgPulseTimeoutInSeconds";
        public const string sg_XbToSgReplayWindow = "sg_XbToSgReplayWindow";
        public const string sg_XbToSgTimeoutInSeconds = "sg_XbToSgTimeoutInSeconds";
        public const string sginfo_maxRetries = "sginfo_maxRetries";
        public const string sginfo_retrieveForFlowToken = "sginfo_retrieveForFlowToken";
        public const string sginfo_supportedHttpAuthDataVersion = "sginfo_supportedHttpAuthDataVersion";
        public const string sginfo_timeout = "sginfo_timeout";
        public const string sginfo_useOldProtocol = "sginfo_useOldProtocol";
        public const string sginfo_verifyAuth = "sginfo_verifyAuth";
        public const string sginfo_verifyTestTitleVersion = "sginfo_verifyTestTitleVersion";
        public const string signature_crlRevocationMode = "signature_crlRevocationMode";
        public const string signature_digestReloadInterval = "signature_digestReloadInterval";
        public const string signature_licenseTransferMinDaysToRestart = "signature_licenseTransferMinDaysToRestart";
        public const string signature_licenseTransferTimeoutInMinutes = "signature_licenseTransferTimeoutInMinutes";
        public const string signature_machineReloadInterval = "signature_machineReloadInterval";
        public const string signature_serviceKeyType = "signature_serviceKeyType";
        public const string signature_serviceKeyVersion = "signature_serviceKeyVersion";
        public const string signature_titleReloadInterval = "signature_titleReloadInterval";
        public const string signature_userReloadInterval = "signature_userReloadInterval";
        public const string signature_validateCertificateValidUntilMinutes = "signature_validateCertificateValidUntilMinutes";
        public const string SocialCache_BulkGetBatchMaxSize = "SocialCache_BulkGetBatchMaxSize";
        public const string SocialCache_BytesPerPooledBuffer = "SocialCache_BytesPerPooledBuffer";
        public const string SocialCache_CacheEntryExpirationTimeout = "SocialCache_CacheEntryExpirationTimeout";
        public const string SocialCache_DataThreadpoolSize = "SocialCache_DataThreadpoolSize";
        public const string SocialCache_fastFailBlockIntervalSeconds = "SocialCache_fastFailBlockIntervalSeconds";
        public const string SocialCache_fastFailTimeoutThresholdCount = "SocialCache_fastFailTimeoutThresholdCount";
        public const string SocialCache_fastFailTimeoutTimespanSeconds = "SocialCache_fastFailTimeoutTimespanSeconds";
        public const string SocialCache_MaxClientSockets = "SocialCache_MaxClientSockets";
        public const string SocialCache_MaxMessageBytes = "SocialCache_MaxMessageBytes";
        public const string SocialCache_MaxObjectsPerMessage = "SocialCache_MaxObjectsPerMessage";
        public const string SocialCache_MemCacheDllName = "SocialCache_MemCacheDllName";
        public const string SocialCache_RelationshipsLookupTableBuckets = "SocialCache_RelationshipsLookupTableBuckets";
        public const string SocialCache_replyTimeoutMS = "SocialCache_replyTimeoutMS";
        public const string SocialCache_SocketBufferSize = "SocialCache_SocketBufferSize";
        public const string SocialCache_TCPKeepAliveTimeout = "SocialCache_TCPKeepAliveTimeout";
        public const string SocialCache_UserLookupTableBuckets = "SocialCache_UserLookupTableBuckets";
        public const string stats_AllowAlternateDestination = "stats_AllowAlternateDestination";
        public const string stats_allowTitleReset = "stats_allowTitleReset";
        public const string stats_allowUnverifiedWrite = "stats_allowUnverifiedWrite";
        public const string stats_dbMaxRetry = "stats_dbMaxRetry";
        public const string stats_dbRetryInteval = "stats_dbRetryInteval";
        public const string stats_debugPuid = "stats_debugPuid";
        public const string stats_enableCertificationMode = "stats_enableCertificationMode";
        public const string stats_enableTitlePerfCounters = "stats_enableTitlePerfCounters";
        public const string stats_trackCountersPerLb = "stats_trackCountersPerLb";
        public const string storage_xbancCacheTimeOut = "storage_xbancCacheTimeOut";
        public const string storageFD_allowZeroUserPuidsFromInternet = "storageFD_allowZeroUserPuidsFromInternet";
        public const string storageFD_httpCacheHeader = "storageFD_httpCacheHeader";
        public const string storageFD_httpContentTypeHeader = "storageFD_httpContentTypeHeader";
        public const string storageFD_removeFileSqlTimeout = "storageFD_removeFileSqlTimeout";
        public const string storageFD_verifyAccessTokens = "storageFD_verifyAccessTokens";
        public const string storageFD_writeFileSqlTimeout = "storageFD_writeFileSqlTimeout";
        public const string storageModule_enableXbancCaching = "storageModule_enableXbancCaching";
        public const string storageModule_maxUrlLength = "storageModule_maxUrlLength";
        public const string storageModule_returnFixedResponseCodeForAllCalls = "storageModule_returnFixedResponseCodeForAllCalls";
        public const string storageModule_urlPathRegEx = "storageModule_urlPathRegEx";
        public const string storageModule_urlRedirectPath = "storageModule_urlRedirectPath";
        public const string storageModule_urlReplacementString = "storageModule_urlReplacementString";
        public const string storageModule_urlStringToReplace = "storageModule_urlStringToReplace";
        public const string storageWidget_fakeFrontDoorFailures = "storageWidget_fakeFrontDoorFailures";
        public const string storageWidget_fakeXCache = "storageWidget_fakeXCache";
        public const string storageWidget_fakeXSig = "storageWidget_fakeXSig";
        public const string stringsvr_flushStringsInterval = "stringsvr_flushStringsInterval";
        public const string stringsvr_loadStringsInterval = "stringsvr_loadStringsInterval";
        public const string stringsvr_reportingAggregateKeys = "stringsvr_reportingAggregateKeys";
        public const string sts_cert_subject = "sts_cert_subject";
        public const string sts_machine_token_expiration_seconds = "sts_machine_token_expiration_seconds";
        public const string sts_partner_token_expiration_seconds = "sts_partner_token_expiration_seconds";
        public const string sts_token_issuer_name = "sts_token_issuer_name";
        public const string sts_token_window_minutes = "sts_token_window_minutes";
        public const string sts_user_token_expiration_seconds = "sts_user_token_expiration_seconds";
        public const string svct_heartbeatTimeout = "svct_heartbeatTimeout";
        public const string tagrecycle_comber_job_batch_size = "tagrecycle_comber_job_batch_size";
        public const string tagrecycle_disassociated_job_batch_size = "tagrecycle_disassociated_job_batch_size";
        public const string tagrecycle_disassociater_high_value_files = "tagrecycle_disassociater_high_value_files";
        public const string tagrecycle_disassociater_reservation_console_id = "tagrecycle_disassociater_reservation_console_id";
        public const string tagrecycle_emailer_job_batch_size = "tagrecycle_emailer_job_batch_size";
        public const string tagrecycle_emailer_job_file_path = "tagrecycle_emailer_job_file_path";
        public const string tagrecycle_emailer1_file_name = "tagrecycle_emailer1_file_name";
        public const string tagrecycle_emailer2_file_name = "tagrecycle_emailer2_file_name";
        public const string TagRecycleCronJobs = "TagRecycleCronJobs";
        public const string testfd_PermissionLevel = "testfd_PermissionLevel";
        public const string titlevault_root = "titlevault_root";
        public const string tokenService_batchSize = "tokenService_batchSize";
        public const string tokenService_considerStaleSeconds = "tokenService_considerStaleSeconds";
        public const string tokenService_delayBaseNumber = "tokenService_delayBaseNumber";
        public const string tokenService_delayExponentFactor = "tokenService_delayExponentFactor";
        public const string tokenService_finalOutputDirectory = "tokenService_finalOutputDirectory";
        public const string tokenService_keyType = "tokenService_keyType";
        public const string tokenService_keyVersion = "tokenService_keyVersion";
        public const string tokenService_maxFailureThreshold = "tokenService_maxFailureThreshold";
        public const string tokenService_maxNumTokens = "tokenService_maxNumTokens";
        public const string tokenService_scsBatchSize = "tokenService_scsBatchSize";
        public const string tokenService_sqlBatchSize = "tokenService_sqlBatchSize";
        public const string tokenService_tempOutputDirectory = "tokenService_tempOutputDirectory";
        public const string tokenService_vetTokens = "tokenService_vetTokens";
        public const string toolsmgmt_filePrefix = "toolsmgmt_filePrefix";
        public const string toolsmgmt_fileshare = "toolsmgmt_fileshare";
        public const string toolsmgmt_pollingInterval = "toolsmgmt_pollingInterval";
        public const string toolsmgmt_SDClient = "toolsmgmt_SDClient";
        public const string toolsmgmt_SDPort = "toolsmgmt_SDPort";
        public const string udpadpt_numOfThreads = "udpadpt_numOfThreads";
        public const string ups_blacklistBlockIntervalSeconds = "ups_blacklistBlockIntervalSeconds";
        public const string ups_blacklistTimeoutThresholdCount = "ups_blacklistTimeoutThresholdCount";
        public const string ups_blacklistTimeoutTimespanSeconds = "ups_blacklistTimeoutTimespanSeconds";
        public const string ups_clientCertName = "ups_clientCertName";
        public const string ups_getProfileTimeoutSeconds = "ups_getProfileTimeoutSeconds";
        public const string ups_partnerId = "ups_partnerId";
        public const string ups_updateProfileTimeoutSeconds = "ups_updateProfileTimeoutSeconds";
        public const string ups_url = "ups_url";
        public const string user_forbiddenNamesReloadIntervalMinutes = "user_forbiddenNamesReloadIntervalMinutes";
        public const string user_nameReservationMinutes = "user_nameReservationMinutes";
        public const string venturarr_aggregateRatingTimeoutSeconds = "venturarr_aggregateRatingTimeoutSeconds";
        public const string venturarr_clientVersion = "venturarr_clientVersion";
        public const string venturarr_customerGroup = "venturarr_customerGroup";
        public const string venturarr_defaultConnectionLimit = "venturarr_defaultConnectionLimit";
        public const string venturarr_deviceId = "venturarr_deviceId";
        public const string venturarr_failFastEnabled = "venturarr_failFastEnabled";
        public const string venturarr_failFastMaxThreshold = "venturarr_failFastMaxThreshold";
        public const string venturarr_failFastMinThreshold = "venturarr_failFastMinThreshold";
        public const string venturarr_failFastTimeWindow = "venturarr_failFastTimeWindow";
        public const string venturarr_formatSuperVuid = "venturarr_formatSuperVuid";
        public const string venturarr_formatVuid = "venturarr_formatVuid";
        public const string venturarr_ignoreSslPolicyErrors = "venturarr_ignoreSslPolicyErrors";
        public const string venturarr_locale = "venturarr_locale";
        public const string venturarr_padCredentialExpiryMilliseconds = "venturarr_padCredentialExpiryMilliseconds";
        public const string venturarr_serviceAuthKeyArray = "venturarr_serviceAuthKeyArray";
        public const string venturarr_serviceAuthKeyIndex = "venturarr_serviceAuthKeyIndex";
        public const string venturarr_serviceDirectoryServiceUrl = "venturarr_serviceDirectoryServiceUrl";
        public const string venturarr_singleRatingTimeoutSeconds = "venturarr_singleRatingTimeoutSeconds";
        public const string venturarr_superUserVuidPart = "venturarr_superUserVuidPart";
        public const string vortex_alwaysUseWorkerThread = "vortex_alwaysUseWorkerThread";
        public const string vortex_cake_stream_recipe_template_xml = "vortex_cake_stream_recipe_template_xml";
        public const string vortex_defaultEventTypeCountWindowSeconds = "vortex_defaultEventTypeCountWindowSeconds";
        public const string vortex_defaultInputEventQueueSize = "vortex_defaultInputEventQueueSize";
        public const string vortex_logweb_v1_p3p = "vortex_logweb_v1_p3p";
        public const string vortex_logweb_v1_producer = "vortex_logweb_v1_producer";
        public const string vortex_maxIoThreads = "vortex_maxIoThreads";
        public const string vortex_maxWorkerThreadLatencyMs = "vortex_maxWorkerThreadLatencyMs";
        public const string vortex_maxWorkerThreads = "vortex_maxWorkerThreads";
        public const string vortex_maxWorkItemQueueSize = "vortex_maxWorkItemQueueSize";
        public const string vortex_minIoThreads = "vortex_minIoThreads";
        public const string vortex_minWorkerThreads = "vortex_minWorkerThreads";
        public const string vortex_numOverlappedIoOperations = "vortex_numOverlappedIoOperations";
        public const string vortex_retrieveSgInfoForUnknownEvents = "vortex_retrieveSgInfoForUnknownEvents";
        public const string vortex_udpReceiveBufferSize = "vortex_udpReceiveBufferSize";
        public const string vortex_unknownEventHeaderVersion = "vortex_unknownEventHeaderVersion";
        public const string wcgeneral_titleListValidSeconds = "wcgeneral_titleListValidSeconds";
        public const string wcsignature_createSignatureURL = "wcsignature_createSignatureURL";
        public const string wcsignature_maximumAdminIdLength = "wcsignature_maximumAdminIdLength";
        public const string wcsignature_maximumVerifySignaturesPerRequest = "wcsignature_maximumVerifySignaturesPerRequest";
        public const string wcsignature_signatureSite = "wcsignature_signatureSite";
        public const string wcsignature_verifySignatureURL = "wcsignature_verifySignatureURL";
        public const string wcstats_AboveMax = "wcstats_AboveMax";
        public const string wcstats_BelowMax = "wcstats_BelowMax";
        public const string wcstats_EnumEntriesMax = "wcstats_EnumEntriesMax";
        public const string wcstats_EnumRawEntriesMax = "wcstats_EnumRawEntriesMax";
        public const string wcstats_EnumRawStartMin = "wcstats_EnumRawStartMin";
        public const string wcstats_EnumStartMax = "wcstats_EnumStartMax";
        public const string wcstats_EnumStartMin = "wcstats_EnumStartMin";
        public const string wcstats_LeaderboardListValidSeconds = "wcstats_LeaderboardListValidSeconds";
        public const string wcstats_RemoveDups = "wcstats_RemoveDups";
        public const string wcstats_SingleAppDomain = "wcstats_SingleAppDomain";
        public const string wcstats_SortByRating = "wcstats_SortByRating";
        public const string wcstats_TagListMax = "wcstats_TagListMax";
        public const string wctoolsmgmt_actionTableXML = "wctoolsmgmt_actionTableXML";
        public const string wctoolsmgmt_autopropLBServer = "wctoolsmgmt_autopropLBServer";
        public const string wctoolsmgmt_autopropMMServer = "wctoolsmgmt_autopropMMServer";
        public const string wctoolsmgmt_concurrentJobs = "wctoolsmgmt_concurrentJobs";
        public const string wctoolsmgmt_pingInterval = "wctoolsmgmt_pingInterval";
        public const string wctoolsmgmt_uploadPathRoot = "wctoolsmgmt_uploadPathRoot";
        public const string wctoolsmgmt_workPathRoot = "wctoolsmgmt_workPathRoot";
        public const string wcusers_alertsSite = "wcusers_alertsSite";
        public const string wcusers_cacheExpirationSeconds = "wcusers_cacheExpirationSeconds";
        public const string wcusers_uacsGetUserSettingsURL = "wcusers_uacsGetUserSettingsURL";
        public const string wcusers_uacsLinkUserURL = "wcusers_uacsLinkUserURL";
        public const string wcusers_uacsSite = "wcusers_uacsSite";
        public const string webSG_capturePath = "webSG_capturePath";
        public const string webSG_certIssuerCN1 = "webSG_certIssuerCN1";
        public const string webSG_certIssuerCN2 = "webSG_certIssuerCN2";
        public const string webSG_certIssuerCN3 = "webSG_certIssuerCN3";
        public const string webSG_certIssuerCN4 = "webSG_certIssuerCN4";
        public const string webSG_maxInReqSize = "webSG_maxInReqSize";
        public const string wiredata_postLimit = "wiredata_postLimit";
        public const string wiredata_stringLimit = "wiredata_stringLimit";
        public const string wiretap_AuthDataReplyPort = "wiretap_AuthDataReplyPort";
        public const string wiretap_AuthDataWaitTimeInSecs = "wiretap_AuthDataWaitTimeInSecs";
        public const string wiretap_DumpDirectory = "wiretap_DumpDirectory";
        public const string wiretap_MaxNumOfRetrys = "wiretap_MaxNumOfRetrys";
        public const string wiretap_MaxNumOfTaps = "wiretap_MaxNumOfTaps";
        public const string wiretap_MaxSGAuthDataRetry = "wiretap_MaxSGAuthDataRetry";
        public const string wiretap_NumOfCarrierNodes = "wiretap_NumOfCarrierNodes";
        public const string wiretap_NumOfReceiverNodes = "wiretap_NumOfReceiverNodes";
        public const string wiretap_PacketBufferSize = "wiretap_PacketBufferSize";
        public const string wiretap_SGSessionTimeoutInSecs = "wiretap_SGSessionTimeoutInSecs";
        public const string wiretap_UnwantedIPs = "wiretap_UnwantedIPs";
        public const string wmis_allowUrlOverride = "wmis_allowUrlOverride";
        public const string wmis_apiMaxRetryAttempts = "wmis_apiMaxRetryAttempts";
        public const string wmis_clientCertSubject = "wmis_clientCertSubject";
        public const string wmis_dmpPurchaseGlobalVideoCampaignID = "wmis_dmpPurchaseGlobalVideoCampaignID";
        public const string wmis_dmpPurchaseGlobalVideoSKU = "wmis_dmpPurchaseGlobalVideoSKU";
        public const string wmis_dmpPurchaseVideoCategory = "wmis_dmpPurchaseVideoCategory";
        public const string wmis_failFastBlockIntervalSeconds = "wmis_failFastBlockIntervalSeconds";
        public const string wmis_failFastThresholdCount = "wmis_failFastThresholdCount";
        public const string wmis_failFastThresholdIntervalSeconds = "wmis_failFastThresholdIntervalSeconds";
        public const string wmis_getVideoPurchaseDetailsTimeoutSeconds = "wmis_getVideoPurchaseDetailsTimeoutSeconds";
        public const string wmis_serviceUrl = "wmis_serviceUrl";
        public const string xarb_AllowAlternateDestination = "xarb_AllowAlternateDestination";
        public const string xarb_BundleRetryPeriodInSeconds = "xarb_BundleRetryPeriodInSeconds";
        public const string xarb_EnableDebugResult = "xarb_EnableDebugResult";
        public const string xarb_GarbageCollectionIntervalInSeconds = "xarb_GarbageCollectionIntervalInSeconds";
        public const string xarb_InterfaceBucketInterceptThrottleInMillis = "xarb_InterfaceBucketInterceptThrottleInMillis";
        public const string xarb_MaxBundleRetrySeconds = "xarb_MaxBundleRetrySeconds";
        public const string xarb_MaxDelayedTrustUpdates = "xarb_MaxDelayedTrustUpdates";
        public const string xarb_MaxSessionSeconds = "xarb_MaxSessionSeconds";
        public const string xarb_MaxStatsBundleSize = "xarb_MaxStatsBundleSize";
        public const string xarb_MaxTournamentBundleSize = "xarb_MaxTournamentBundleSize";
        public const string xarb_MemoryUsageHighWaterMark = "xarb_MemoryUsageHighWaterMark";
        public const string xarb_MemoryUsageLowWaterMark = "xarb_MemoryUsageLowWaterMark";
        public const string xarb_MigrationWaitWindowMinutes = "xarb_MigrationWaitWindowMinutes";
        public const string xarb_NumberFlushBundleThreads = "xarb_NumberFlushBundleThreads";
        public const string xarb_NumberFlushTrustRatingThreads = "xarb_NumberFlushTrustRatingThreads";
        public const string xarb_SessionTimeoutExtensionSeconds = "xarb_SessionTimeoutExtensionSeconds";
        public const string xarb_TitleParameterReloadPeriodInSeconds = "xarb_TitleParameterReloadPeriodInSeconds";
        public const string xarb_TrailingReportRetriesWaitSeconds = "xarb_TrailingReportRetriesWaitSeconds";
        public const string xarb_TrustFlushPeriodInSeconds = "xarb_TrustFlushPeriodInSeconds";
        public const string xarb_TrustIdleSecondsBeforeFlush = "xarb_TrustIdleSecondsBeforeFlush";
        public const string xarb_TrustSummationExecutionTimeInSeconds = "xarb_TrustSummationExecutionTimeInSeconds";
        public const string xarb_TrustSummationPeriodInSeconds = "xarb_TrustSummationPeriodInSeconds";
        public const string xarb_TrustSummationRetryInSeconds = "xarb_TrustSummationRetryInSeconds";
        public const string xarb_TrustSummationTimeoutSeconds = "xarb_TrustSummationTimeoutSeconds";
        public const string xarb_VerboseLogging = "xarb_VerboseLogging";
        public const string xbanc_context_duration_alert_limit = "xbanc_context_duration_alert_limit";
        public const string xbanc_fastFailBlockIntervalSeconds = "xbanc_fastFailBlockIntervalSeconds";
        public const string xbanc_fastFailTimeoutThresholdCount = "xbanc_fastFailTimeoutThresholdCount";
        public const string xbanc_fastFailTimeoutTimespanSeconds = "xbanc_fastFailTimeoutTimespanSeconds";
        public const string xbanc_heartbeat_interval = "xbanc_heartbeat_interval";
        public const string xbanc_localCacheItemDuration = "xbanc_localCacheItemDuration";
        public const string xbanc_localCacheMaxSize = "xbanc_localCacheMaxSize";
        public const string xbanc_low_water_data_storage_bytes = "xbanc_low_water_data_storage_bytes";
        public const string xbanc_max_key_length = "xbanc_max_key_length";
        public const string xbanc_record_maintenance_period = "xbanc_record_maintenance_period";
        public const string xbanc_replyTimeout = "xbanc_replyTimeout";
        public const string xbanc_total_data_storage_bytes = "xbanc_total_data_storage_bytes";
        public const string xbos_allowMultiItemSubmitOrderTransactions = "xbos_allowMultiItemSubmitOrderTransactions";
        public const string xbos_auditEnabled = "xbos_auditEnabled";
        public const string xbos_AutoCacheFlushHour = "xbos_AutoCacheFlushHour";
        public const string xbos_blockPurchaseMediaOffersSubmitOrderTransactions = "xbos_blockPurchaseMediaOffersSubmitOrderTransactions";
        public const string xbos_CTPPurchaseTransactionConsiderFailedSeconds = "xbos_CTPPurchaseTransactionConsiderFailedSeconds";
        public const string xbos_ctpTimeConversionRatio = "xbos_ctpTimeConversionRatio";
        public const string xbos_CTPTransactionExpiredSeconds = "xbos_CTPTransactionExpiredSeconds";
        public const string xbos_EnablePaymentTypeIdSupportInZuneCatalog = "xbos_EnablePaymentTypeIdSupportInZuneCatalog";
        public const string xbos_gfwlOrderAttributeGuid = "xbos_gfwlOrderAttributeGuid";
        public const string xbos_limitedChildContentPurchaseCountryList = "xbos_limitedChildContentPurchaseCountryList";
        public const string xbos_limitedChildOfferTypePurchaseCountryList = "xbos_limitedChildOfferTypePurchaseCountryList";
        public const string xbos_MaxCacheSize_ContentEnumerate = "xbos_MaxCacheSize_ContentEnumerate";
        public const string xbos_MaxCacheSize_EnumerateTitlesByFilter = "xbos_MaxCacheSize_EnumerateTitlesByFilter";
        public const string xbos_MaxCacheSize_GetTitleDetails = "xbos_MaxCacheSize_GetTitleDetails";
        public const string xbos_newContentWindowHours = "xbos_newContentWindowHours";
        public const string xbos_populateNewPurchaseHistoryFromOldPurchase = "xbos_populateNewPurchaseHistoryFromOldPurchase";
        public const string xbos_pumpCTPPurchaseQueue = "xbos_pumpCTPPurchaseQueue";
        public const string xbos_pumpOffsetOrderQueue = "xbos_pumpOffsetOrderQueue";
        public const string xbos_pumpSubmitOrderQueue = "xbos_pumpSubmitOrderQueue";
        public const string xbos_queuePumpIntervalSeconds = "xbos_queuePumpIntervalSeconds";
        public const string xbos_submitOrderTransactionConsiderFailedSeconds = "xbos_submitOrderTransactionConsiderFailedSeconds";
        public const string xbos_submitOrderTransactionExpiredSeconds = "xbos_submitOrderTransactionExpiredSeconds";
        public const string xbos_subscriptionMaxTimeCredit = "xbos_subscriptionMaxTimeCredit";
        public const string xbos_titleActivation_disableAllTitles = "xbos_titleActivation_disableAllTitles";
        public const string xbos_useExternalVideoMarketplaceCatalog = "xbos_useExternalVideoMarketplaceCatalog";
        public const string xbos_xbox360OrderAttributeGuid = "xbos_xbox360OrderAttributeGuid";
        public const string xcache_connection_receive_timeout_milliseconds = "xcache_connection_receive_timeout_milliseconds";
        public const string xcache_connection_send_timeout_milliseconds = "xcache_connection_send_timeout_milliseconds";
        public const string xcache_connectionTimeoutSeconds = "xcache_connectionTimeoutSeconds";
        public const string xcache_db_batchSize = "xcache_db_batchSize";
        public const string xcache_db_pollingInterval = "xcache_db_pollingInterval";
        public const string xcache_db_transactionTimeout = "xcache_db_transactionTimeout";
        public const string xcache_db_usedatabaselocks = "xcache_db_usedatabaselocks";
        public const string xcache_gamertag_hash_buckets = "xcache_gamertag_hash_buckets";
        public const string XCache_MaxClientSockets = "XCache_MaxClientSockets";
        public const string XCache_MaxMessageBytes = "XCache_MaxMessageBytes";
        public const string xcache_maxPipeConnections = "xcache_maxPipeConnections";
        public const string xcache_memory_page_size = "xcache_memory_page_size";
        public const string xcache_passport_hash_buckets = "xcache_passport_hash_buckets";
        public const string XCache_SocketBufferSize = "XCache_SocketBufferSize";
        public const string xcache_test_num_users = "xcache_test_num_users";
        public const string xcache_test_random_seed = "xcache_test_random_seed";
        public const string xcache_userid_hash_buckets = "xcache_userid_hash_buckets";
        public const string xcbk_auditEnabled = "xcbk_auditEnabled";
        public const string xcbk_billingNotificationTimeout = "xcbk_billingNotificationTimeout";
        public const string xcbk_scs_heartbeatTimeout = "xcbk_scs_heartbeatTimeout";
        public const string xcbk_sslCertSubject = "xcbk_sslCertSubject";
        public const string XConnSrv_BulkGetBatchMaxSize = "XConnSrv_BulkGetBatchMaxSize";
        public const string XConnSrv_BytesPerPooledBuffer = "XConnSrv_BytesPerPooledBuffer";
        public const string XConnSrv_DataThreadpoolSize = "XConnSrv_DataThreadpoolSize";
        public const string XConnSrv_MaxClientSockets = "XConnSrv_MaxClientSockets";
        public const string XConnSrv_MaxMessageBytes = "XConnSrv_MaxMessageBytes";
        public const string XConnSrv_MaxObjectsPerMessage = "XConnSrv_MaxObjectsPerMessage";
        public const string XConnSrv_MaxSubscriptionsPerConnection = "XConnSrv_MaxSubscriptionsPerConnection";
        public const string XConnSrv_MemCacheDllName = "XConnSrv_MemCacheDllName";
        public const string XConnSrv_NumLookupTableBuckets = "XConnSrv_NumLookupTableBuckets";
        public const string XConnSrv_SocketBufferSize = "XConnSrv_SocketBufferSize";
        public const string XConnSrv_TCPKeepAliveTimeout = "XConnSrv_TCPKeepAliveTimeout";
        public const string XConnSrv_UseSGAuth = "XConnSrv_UseSGAuth";
        public const string xcrypto_DoRealPakTest = "xcrypto_DoRealPakTest";
        public const string xcrypto_useNCipher = "xcrypto_useNCipher";
        public const string xcrypto_useTestKey = "xcrypto_useTestKey";
        public const string xds_ARPRetryEventThrottle = "xds_ARPRetryEventThrottle";
        public const string xds_ARPRetryIntervalInSeconds = "xds_ARPRetryIntervalInSeconds";
        public const string xds_cacheHashTableSize = "xds_cacheHashTableSize";
        public const string xds_cacheSize = "xds_cacheSize";
        public const string xds_eventCacheThrottleLifeTimeInSeconds = "xds_eventCacheThrottleLifeTimeInSeconds";
        public const string xds_gatewayLookupIntervalInSeconds = "xds_gatewayLookupIntervalInSeconds";
        public const string xds_ICMPReplyAddr = "xds_ICMPReplyAddr";
        public const string xds_infactionLimitPerMinute = "xds_infactionLimitPerMinute";
        public const string xds_maxLogLength = "xds_maxLogLength";
        public const string xds_minICMPRequestLength = "xds_minICMPRequestLength";
        public const string xds_minLogRequestLength = "xds_minLogRequestLength";
        public const string xds_numberOfProcessingThreads = "xds_numberOfProcessingThreads";
        public const string xds_packetBufferSize = "xds_packetBufferSize";
        public const string xds_port = "xds_port";
        public const string xds_skewTimeInMilliSecs = "xds_skewTimeInMilliSecs";
        public const string xds_TOS = "xds_TOS";
        public const string xds_TTL = "xds_TTL";
        public const string xevents_buffers = "xevents_buffers";
        public const string xevents_threads = "xevents_threads";
        public const string xlfsmon_AdminFdURL = "xlfsmon_AdminFdURL";
        public const string xlfsmon_ClientCertificateName = "xlfsmon_ClientCertificateName";
        public const string xlfsmon_ClientCertificateThumbprint = "xlfsmon_ClientCertificateThumbprint";
        public const string xlfsmon_ClientFdURL = "xlfsmon_ClientFdURL";
        public const string xlfsmon_DownloaderPath = "xlfsmon_DownloaderPath";
        public const string xlfsmon_EnvironmentName = "xlfsmon_EnvironmentName";
        public const string xlfsmon_ProxyURL = "xlfsmon_ProxyURL";
        public const string xlfsmon_SaveDirectory = "xlfsmon_SaveDirectory";
        public const string xlfsmon_SubscriptionId = "xlfsmon_SubscriptionId";
        public const string xlfsmon_UseRealSTS = "xlfsmon_UseRealSTS";
        public const string xmatchfd_defaultSessionExpiration = "xmatchfd_defaultSessionExpiration";
        public const string xmatchfd_disableAffiliateQuery = "xmatchfd_disableAffiliateQuery";
        public const string xmatchfd_enableAuthCheck = "xmatchfd_enableAuthCheck";
        public const string xmatchfd_enableTitlePerfCounters = "xmatchfd_enableTitlePerfCounters";
        public const string xmatchfd_fastFailBlockIntervalSeconds = "xmatchfd_fastFailBlockIntervalSeconds";
        public const string xmatchfd_fastFailBucketIntervalSeconds = "xmatchfd_fastFailBucketIntervalSeconds";
        public const string xmatchfd_fastFailNumBuckets = "xmatchfd_fastFailNumBuckets";
        public const string xmatchfd_fastFailReservedThreadsPerDB = "xmatchfd_fastFailReservedThreadsPerDB";
        public const string xmatchfd_fastFailTimeoutThresholdCount = "xmatchfd_fastFailTimeoutThresholdCount";
        public const string xmatchfd_fastFailTimeoutTimespanSeconds = "xmatchfd_fastFailTimeoutTimespanSeconds";
        public const string xmatchfd_fastFailTimeTolerance = "xmatchfd_fastFailTimeTolerance";
        public const string xmatchfd_fastFailTotalSharedThreads = "xmatchfd_fastFailTotalSharedThreads";
        public const string xmatchfd_insertRetries = "xmatchfd_insertRetries";
        public const string xmatchfd_nolockRetries = "xmatchfd_nolockRetries";
        public const string xmatchfd_relaxXenonValidation = "xmatchfd_relaxXenonValidation";
        public const string xmatchfd_sessioncacheexpiration = "xmatchfd_sessioncacheexpiration";
        public const string xmatchfd_valueOfAvoidingMe = "xmatchfd_valueOfAvoidingMe";
        public const string xmatchfd_valueOfCompletedGame = "xmatchfd_valueOfCompletedGame";
        public const string xmatchfd_valueOfFriend = "xmatchfd_valueOfFriend";
        public const string xmatchfd_valueOfNegativeFeedback = "xmatchfd_valueOfNegativeFeedback";
        public const string xmatchfd_valueOfPositiveFeedback = "xmatchfd_valueOfPositiveFeedback";
        public const string xmgmt_area_aainfo = "xmgmt_area_aainfo";
        public const string xmgmt_area_aamodule = "xmgmt_area_aamodule";
        public const string xmgmt_area_AccelerationClient = "xmgmt_area_AccelerationClient";
        public const string xmgmt_area_AccelerationDebug = "xmgmt_area_AccelerationDebug";
        public const string xmgmt_area_AccelerationProxy = "xmgmt_area_AccelerationProxy";
        public const string xmgmt_area_ASkdc = "xmgmt_area_ASkdc";
        public const string xmgmt_area_atTrace = "xmgmt_area_atTrace";
        public const string xmgmt_area_audit = "xmgmt_area_audit";
        public const string xmgmt_area_authsglog = "xmgmt_area_authsglog";
        public const string xmgmt_area_authsgtrace = "xmgmt_area_authsgtrace";
        public const string xmgmt_area_bcfgtrace = "xmgmt_area_bcfgtrace";
        public const string xmgmt_area_blackbox = "xmgmt_area_blackbox";
        public const string xmgmt_area_blstTrace = "xmgmt_area_blstTrace";
        public const string xmgmt_area_catalog = "xmgmt_area_catalog";
        public const string xmgmt_area_catalogwatcherlog = "xmgmt_area_catalogwatcherlog";
        public const string xmgmt_area_cfgtrace = "xmgmt_area_cfgtrace";
        public const string xmgmt_area_checkready = "xmgmt_area_checkready";
        public const string xmgmt_area_cleanclips = "xmgmt_area_cleanclips";
        public const string xmgmt_area_cleansermissingdata = "xmgmt_area_cleansermissingdata";
        public const string xmgmt_area_cleansertrace = "xmgmt_area_cleansertrace";
        public const string xmgmt_area_computil = "xmgmt_area_computil";
        public const string xmgmt_area_contentutiltrace = "xmgmt_area_contentutiltrace";
        public const string xmgmt_area_crontest = "xmgmt_area_crontest";
        public const string xmgmt_area_crontrace = "xmgmt_area_crontrace";
        public const string xmgmt_area_cryptomgr = "xmgmt_area_cryptomgr";
        public const string xmgmt_area_cryptotools = "xmgmt_area_cryptotools";
        public const string xmgmt_area_ctpTransactionServiceLog = "xmgmt_area_ctpTransactionServiceLog";
        public const string xmgmt_area_ctpTransactionServiceTrace = "xmgmt_area_ctpTransactionServiceTrace";
        public const string xmgmt_area_ctxDebug = "xmgmt_area_ctxDebug";
        public const string xmgmt_area_deactivator = "xmgmt_area_deactivator";
        public const string xmgmt_area_Debug = "xmgmt_area_Debug";
        public const string xmgmt_area_DefaultNtLog = "xmgmt_area_DefaultNtLog";
        public const string xmgmt_area_DefaultTrace = "xmgmt_area_DefaultTrace";
        public const string xmgmt_area_dmplog = "xmgmt_area_dmplog";
        public const string xmgmt_area_dmptrace = "xmgmt_area_dmptrace";
        public const string xmgmt_area_domTrace = "xmgmt_area_domTrace";
        public const string xmgmt_area_DOS = "xmgmt_area_DOS";
        public const string xmgmt_area_ElimEntrants = "xmgmt_area_ElimEntrants";
        public const string xmgmt_area_ElimEvents = "xmgmt_area_ElimEvents";
        public const string xmgmt_area_Elimination = "xmgmt_area_Elimination";
        public const string xmgmt_area_elimtest = "xmgmt_area_elimtest";
        public const string xmgmt_area_enfTrace = "xmgmt_area_enfTrace";
        public const string xmgmt_area_enmrdfTrace = "xmgmt_area_enmrdfTrace";
        public const string xmgmt_area_espengine = "xmgmt_area_espengine";
        public const string xmgmt_area_EventService = "xmgmt_area_EventService";
        public const string xmgmt_area_feedbacklog = "xmgmt_area_feedbacklog";
        public const string xmgmt_area_FeedbackProxy = "xmgmt_area_FeedbackProxy";
        public const string xmgmt_area_feedbackTrace = "xmgmt_area_feedbackTrace";
        public const string xmgmt_area_finbusLog = "xmgmt_area_finbusLog";
        public const string xmgmt_area_finbusTrace = "xmgmt_area_finbusTrace";
        public const string xmgmt_area_FlokenMap = "xmgmt_area_FlokenMap";
        public const string xmgmt_area_fseLog = "xmgmt_area_fseLog";
        public const string xmgmt_area_fseTrace = "xmgmt_area_fseTrace";
        public const string xmgmt_area_geoFenceLog = "xmgmt_area_geoFenceLog";
        public const string xmgmt_area_geoFenceTrace = "xmgmt_area_geoFenceTrace";
        public const string xmgmt_area_GetPostalCode = "xmgmt_area_GetPostalCode";
        public const string xmgmt_area_glcTrace = "xmgmt_area_glcTrace";
        public const string xmgmt_area_graduateUserTrace = "xmgmt_area_graduateUserTrace";
        public const string xmgmt_area_gtqTrace = "xmgmt_area_gtqTrace";
        public const string xmgmt_area_Integration = "xmgmt_area_Integration";
        public const string xmgmt_area_KdcBase = "xmgmt_area_KdcBase";
        public const string xmgmt_area_KdcCore = "xmgmt_area_KdcCore";
        public const string xmgmt_area_kdcmanaged = "xmgmt_area_kdcmanaged";
        public const string xmgmt_area_LbsTrace = "xmgmt_area_LbsTrace";
        public const string xmgmt_area_lbsvrclient = "xmgmt_area_lbsvrclient";
        public const string xmgmt_area_listsTrace = "xmgmt_area_listsTrace";
        public const string xmgmt_area_livecachelog = "xmgmt_area_livecachelog";
        public const string xmgmt_area_livecachetrace = "xmgmt_area_livecachetrace";
        public const string xmgmt_area_livepxy = "xmgmt_area_livepxy";
        public const string xmgmt_area_livepxylog = "xmgmt_area_livepxylog";
        public const string xmgmt_area_log = "xmgmt_area_log";
        public const string xmgmt_area_LogCleanser = "xmgmt_area_LogCleanser";
        public const string xmgmt_area_LogCode = "xmgmt_area_LogCode";
        public const string xmgmt_area_LogCodeWindows = "xmgmt_area_LogCodeWindows";
        public const string xmgmt_area_LogCollectorModuleLog = "xmgmt_area_LogCollectorModuleLog";
        public const string xmgmt_area_logCollectorModuleTrace = "xmgmt_area_logCollectorModuleTrace";
        public const string xmgmt_area_LogDvd = "xmgmt_area_LogDvd";
        public const string xmgmt_area_LogTitle = "xmgmt_area_LogTitle";
        public const string xmgmt_area_LogWindows = "xmgmt_area_LogWindows";
        public const string xmgmt_area_lua = "xmgmt_area_lua";
        public const string xmgmt_area_marketplacecatalog = "xmgmt_area_marketplacecatalog";
        public const string xmgmt_area_matchdblog = "xmgmt_area_matchdblog";
        public const string xmgmt_area_matchdbtrace = "xmgmt_area_matchdbtrace";
        public const string xmgmt_area_matchprestrace = "xmgmt_area_matchprestrace";
        public const string xmgmt_area_MatchProxy = "xmgmt_area_MatchProxy";
        public const string xmgmt_area_matchtrace = "xmgmt_area_matchtrace";
        public const string xmgmt_area_MessageProxy = "xmgmt_area_MessageProxy";
        public const string xmgmt_area_messagingfd = "xmgmt_area_messagingfd";
        public const string xmgmt_area_messagingfdLog = "xmgmt_area_messagingfdLog";
        public const string xmgmt_area_MessagingLog = "xmgmt_area_MessagingLog";
        public const string xmgmt_area_metro = "xmgmt_area_metro";
        public const string xmgmt_area_mllog = "xmgmt_area_mllog";
        public const string xmgmt_area_mltrace = "xmgmt_area_mltrace";
        public const string xmgmt_area_msgmanager = "xmgmt_area_msgmanager";
        public const string xmgmt_area_msnrraggregationlog = "xmgmt_area_msnrraggregationlog";
        public const string xmgmt_area_msnrraggregationtrace = "xmgmt_area_msnrraggregationtrace";
        public const string xmgmt_area_msnrrLog = "xmgmt_area_msnrrLog";
        public const string xmgmt_area_msnrrTrace = "xmgmt_area_msnrrTrace";
        public const string xmgmt_area_musicnetLog = "xmgmt_area_musicnetLog";
        public const string xmgmt_area_musicnetTrace = "xmgmt_area_musicnetTrace";
        public const string xmgmt_area_nametrace = "xmgmt_area_nametrace";
        public const string xmgmt_area_NicMgr = "xmgmt_area_NicMgr";
        public const string xmgmt_area_NotificationDebug = "xmgmt_area_NotificationDebug";
        public const string xmgmt_area_NotificationLog = "xmgmt_area_NotificationLog";
        public const string xmgmt_area_nrTrace = "xmgmt_area_nrTrace";
        public const string xmgmt_area_offer = "xmgmt_area_offer";
        public const string xmgmt_area_oledbw = "xmgmt_area_oledbw";
        public const string xmgmt_area_passportLog = "xmgmt_area_passportLog";
        public const string xmgmt_area_passportTrace = "xmgmt_area_passportTrace";
        public const string xmgmt_area_pathTrace = "xmgmt_area_pathTrace";
        public const string xmgmt_area_PingLog = "xmgmt_area_PingLog";
        public const string xmgmt_area_PipeDbg = "xmgmt_area_PipeDbg";
        public const string xmgmt_area_plugintest = "xmgmt_area_plugintest";
        public const string xmgmt_area_Policy = "xmgmt_area_Policy";
        public const string xmgmt_area_PPALoader = "xmgmt_area_PPALoader";
        public const string xmgmt_area_PresenceDebug = "xmgmt_area_PresenceDebug";
        public const string xmgmt_area_PresenceFDDebug = "xmgmt_area_PresenceFDDebug";
        public const string xmgmt_area_PresenceFDLog = "xmgmt_area_PresenceFDLog";
        public const string xmgmt_area_PresenceLog = "xmgmt_area_PresenceLog";
        public const string xmgmt_area_PresenceProxy = "xmgmt_area_PresenceProxy";
        public const string xmgmt_area_PresenceRPDebug = "xmgmt_area_PresenceRPDebug";
        public const string xmgmt_area_profilelog = "xmgmt_area_profilelog";
        public const string xmgmt_area_progresslog = "xmgmt_area_progresslog";
        public const string xmgmt_area_prov = "xmgmt_area_prov";
        public const string xmgmt_area_provdr = "xmgmt_area_provdr";
        public const string xmgmt_area_provisioning = "xmgmt_area_provisioning";
        public const string xmgmt_area_pss = "xmgmt_area_pss";
        public const string xmgmt_area_puidmgr = "xmgmt_area_puidmgr";
        public const string xmgmt_area_QFlag = "xmgmt_area_QFlag";
        public const string xmgmt_area_QueryTest = "xmgmt_area_QueryTest";
        public const string xmgmt_area_ratingstrace = "xmgmt_area_ratingstrace";
        public const string xmgmt_area_rdfTrace = "xmgmt_area_rdfTrace";
        public const string xmgmt_area_readsitekeys = "xmgmt_area_readsitekeys";
        public const string xmgmt_area_replacePassportTrace = "xmgmt_area_replacePassportTrace";
        public const string xmgmt_area_ReportConnection = "xmgmt_area_ReportConnection";
        public const string xmgmt_area_Reporting = "xmgmt_area_Reporting";
        public const string xmgmt_area_Reporting_v2 = "xmgmt_area_Reporting_v2";
        public const string xmgmt_area_rfhTrace = "xmgmt_area_rfhTrace";
        public const string xmgmt_area_rmfTrace = "xmgmt_area_rmfTrace";
        public const string xmgmt_area_selog = "xmgmt_area_selog";
        public const string xmgmt_area_serialnumber = "xmgmt_area_serialnumber";
        public const string xmgmt_area_ServHlpDebug = "xmgmt_area_ServHlpDebug";
        public const string xmgmt_area_SgClientStats = "xmgmt_area_SgClientStats";
        public const string xmgmt_area_sginfotrace = "xmgmt_area_sginfotrace";
        public const string xmgmt_area_SGProxy = "xmgmt_area_SGProxy";
        public const string xmgmt_area_soaptrace = "xmgmt_area_soaptrace";
        public const string xmgmt_area_SocialCacheAPI = "xmgmt_area_SocialCacheAPI";
        public const string xmgmt_area_SocialCacheConnection = "xmgmt_area_SocialCacheConnection";
        public const string xmgmt_area_SocialCacheLog = "xmgmt_area_SocialCacheLog";
        public const string xmgmt_area_spslog = "xmgmt_area_spslog";
        public const string xmgmt_area_spsproxy = "xmgmt_area_spsproxy";
        public const string xmgmt_area_spsproxyLog = "xmgmt_area_spsproxyLog";
        public const string xmgmt_area_spsqueuetrace = "xmgmt_area_spsqueuetrace";
        public const string xmgmt_area_spstrace = "xmgmt_area_spstrace";
        public const string xmgmt_area_sqltrace = "xmgmt_area_sqltrace";
        public const string xmgmt_area_statslog = "xmgmt_area_statslog";
        public const string xmgmt_area_stfdTrace = "xmgmt_area_stfdTrace";
        public const string xmgmt_area_stlog = "xmgmt_area_stlog";
        public const string xmgmt_area_storageHealthTrace = "xmgmt_area_storageHealthTrace";
        public const string xmgmt_area_StorageModuleLog = "xmgmt_area_StorageModuleLog";
        public const string xmgmt_area_storageModuleTrace = "xmgmt_area_storageModuleTrace";
        public const string xmgmt_area_storageUtilsTrace = "xmgmt_area_storageUtilsTrace";
        public const string xmgmt_area_stringLog = "xmgmt_area_stringLog";
        public const string xmgmt_area_StringProxy = "xmgmt_area_StringProxy";
        public const string xmgmt_area_stringSvrHealthTrace = "xmgmt_area_stringSvrHealthTrace";
        public const string xmgmt_area_stringTrace = "xmgmt_area_stringTrace";
        public const string xmgmt_area_sts = "xmgmt_area_sts";
        public const string xmgmt_area_ststrace = "xmgmt_area_ststrace";
        public const string xmgmt_area_subcodemgr = "xmgmt_area_subcodemgr";
        public const string xmgmt_area_switchPassportTrace = "xmgmt_area_switchPassportTrace";
        public const string xmgmt_area_synccastLog = "xmgmt_area_synccastLog";
        public const string xmgmt_area_synccastTrace = "xmgmt_area_synccastTrace";
        public const string xmgmt_area_TagRecycleCronJobs = "xmgmt_area_TagRecycleCronJobs";
        public const string xmgmt_area_TALKER = "xmgmt_area_TALKER";
        public const string xmgmt_area_TCPCnt = "xmgmt_area_TCPCnt";
        public const string xmgmt_area_TCPConnection = "xmgmt_area_TCPConnection";
        public const string xmgmt_area_TeamProxy = "xmgmt_area_TeamProxy";
        public const string xmgmt_area_TeamsLog = "xmgmt_area_TeamsLog";
        public const string xmgmt_area_Test = "xmgmt_area_Test";
        public const string xmgmt_area_testfd = "xmgmt_area_testfd";
        public const string xmgmt_area_TestUtilities = "xmgmt_area_TestUtilities";
        public const string xmgmt_area_title = "xmgmt_area_title";
        public const string xmgmt_area_tmrlog = "xmgmt_area_tmrlog";
        public const string xmgmt_area_tokenTrace = "xmgmt_area_tokenTrace";
        public const string xmgmt_area_toolspslog = "xmgmt_area_toolspslog";
        public const string xmgmt_area_ToolsSrv = "xmgmt_area_ToolsSrv";
        public const string xmgmt_area_ToolsSrvLog = "xmgmt_area_ToolsSrvLog";
        public const string xmgmt_area_trace = "xmgmt_area_trace";
        public const string xmgmt_area_UDPADAPT = "xmgmt_area_UDPADAPT";
        public const string xmgmt_area_UDPADPTLog = "xmgmt_area_UDPADPTLog";
        public const string xmgmt_area_UDPMGR = "xmgmt_area_UDPMGR";
        public const string xmgmt_area_UNITTEST = "xmgmt_area_UNITTEST";
        public const string xmgmt_area_user2 = "xmgmt_area_user2";
        public const string xmgmt_area_userbillinginfo = "xmgmt_area_userbillinginfo";
        public const string xmgmt_area_Vlan = "xmgmt_area_Vlan";
        public const string xmgmt_area_VortexFlow = "xmgmt_area_VortexFlow";
        public const string xmgmt_area_VortexOutput = "xmgmt_area_VortexOutput";
        public const string xmgmt_area_VortexOutputUnknown = "xmgmt_area_VortexOutputUnknown";
        public const string xmgmt_area_VortexTrace = "xmgmt_area_VortexTrace";
        public const string xmgmt_area_voucher = "xmgmt_area_voucher";
        public const string xmgmt_area_wcAlertsLog = "xmgmt_area_wcAlertsLog";
        public const string xmgmt_area_wcgenerallog = "xmgmt_area_wcgenerallog";
        public const string xmgmt_area_wcgeneraltrace = "xmgmt_area_wcgeneraltrace";
        public const string xmgmt_area_wcMessagingLog = "xmgmt_area_wcMessagingLog";
        public const string xmgmt_area_wcMessagingTrace = "xmgmt_area_wcMessagingTrace";
        public const string xmgmt_area_wcmusiclog = "xmgmt_area_wcmusiclog";
        public const string xmgmt_area_wcpresencelog = "xmgmt_area_wcpresencelog";
        public const string xmgmt_area_wcQueryLog = "xmgmt_area_wcQueryLog";
        public const string xmgmt_area_wcsignaturelog = "xmgmt_area_wcsignaturelog";
        public const string xmgmt_area_wcstatscache = "xmgmt_area_wcstatscache";
        public const string xmgmt_area_wcstatsdomain = "xmgmt_area_wcstatsdomain";
        public const string xmgmt_area_wcstatslog = "xmgmt_area_wcstatslog";
        public const string xmgmt_area_wcstatstrace = "xmgmt_area_wcstatstrace";
        public const string xmgmt_area_wcstoragelog = "xmgmt_area_wcstoragelog";
        public const string xmgmt_area_wcteamslog = "xmgmt_area_wcteamslog";
        public const string xmgmt_area_wctoolsmgmtlog = "xmgmt_area_wctoolsmgmtlog";
        public const string xmgmt_area_wctoolsmgmttrace = "xmgmt_area_wctoolsmgmttrace";
        public const string xmgmt_area_wcuserslog = "xmgmt_area_wcuserslog";
        public const string xmgmt_area_wcutilitieslog = "xmgmt_area_wcutilitieslog";
        public const string xmgmt_area_wcutilitiestrace = "xmgmt_area_wcutilitiestrace";
        public const string xmgmt_area_websg = "xmgmt_area_websg";
        public const string xmgmt_area_WINHTTP = "xmgmt_area_WINHTTP";
        public const string xmgmt_area_WireDataBin = "xmgmt_area_WireDataBin";
        public const string xmgmt_area_WireDataTxt = "xmgmt_area_WireDataTxt";
        public const string xmgmt_area_wmisLog = "xmgmt_area_wmisLog";
        public const string xmgmt_area_wmisTrace = "xmgmt_area_wmisTrace";
        public const string xmgmt_area_wrfTrace = "xmgmt_area_wrfTrace";
        public const string xmgmt_area_wsttrace = "xmgmt_area_wsttrace";
        public const string xmgmt_area_xarblog = "xmgmt_area_xarblog";
        public const string xmgmt_area_XBancClient = "xmgmt_area_XBancClient";
        public const string xmgmt_area_XBancDebug = "xmgmt_area_XBancDebug";
        public const string xmgmt_area_XBancProxy = "xmgmt_area_XBancProxy";
        public const string xmgmt_area_xbos = "xmgmt_area_xbos";
        public const string xmgmt_area_xboxcom = "xmgmt_area_xboxcom";
        public const string xmgmt_area_XCacheClient = "xmgmt_area_XCacheClient";
        public const string xmgmt_area_XCacheData = "xmgmt_area_XCacheData";
        public const string xmgmt_area_XCacheDatabase = "xmgmt_area_XCacheDatabase";
        public const string xmgmt_area_XCacheLog = "xmgmt_area_XCacheLog";
        public const string xmgmt_area_XCacheLookup = "xmgmt_area_XCacheLookup";
        public const string xmgmt_area_XCacheProxy = "xmgmt_area_XCacheProxy";
        public const string xmgmt_area_XCacheService = "xmgmt_area_XCacheService";
        public const string xmgmt_area_xcbk = "xmgmt_area_xcbk";
        public const string xmgmt_area_XConnSrvAPI = "xmgmt_area_XConnSrvAPI";
        public const string xmgmt_area_XConnSrvCache = "xmgmt_area_XConnSrvCache";
        public const string xmgmt_area_XConnSrvConnection = "xmgmt_area_XConnSrvConnection";
        public const string xmgmt_area_XConnSrvLog = "xmgmt_area_XConnSrvLog";
        public const string xmgmt_area_XConnSrvSubscription = "xmgmt_area_XConnSrvSubscription";
        public const string xmgmt_area_XDb = "xmgmt_area_XDb";
        public const string xmgmt_area_Xds = "xmgmt_area_Xds";
        public const string xmgmt_area_Xkdc = "xmgmt_area_Xkdc";
        public const string xmgmt_area_XkdcTicketLog = "xmgmt_area_XkdcTicketLog";
        public const string xmgmt_area_xlastutil = "xmgmt_area_xlastutil";
        public const string xmgmt_area_xlisttrace = "xmgmt_area_xlisttrace";
        public const string xmgmt_area_xmachine = "xmgmt_area_xmachine";
        public const string xmgmt_area_XMACS = "xmgmt_area_XMACS";
        public const string xmgmt_area_XMGMT = "xmgmt_area_XMGMT";
        public const string xmgmt_area_XomInstrumentation = "xmgmt_area_XomInstrumentation";
        public const string xmgmt_area_xqry = "xmgmt_area_xqry";
        public const string xmgmt_area_xrltrace = "xmgmt_area_xrltrace";
        public const string xmgmt_area_xsig = "xmgmt_area_xsig";
        public const string xmgmt_area_xsiglog = "xmgmt_area_xsiglog";
        public const string xmgmt_area_xsuppapi = "xmgmt_area_xsuppapi";
        public const string xmgmt_area_xsuppapiEmailSentLog = "xmgmt_area_xsuppapiEmailSentLog";
        public const string xmgmt_area_xsuppapiLog = "xmgmt_area_xsuppapiLog";
        public const string xmgmt_area_xuacs = "xmgmt_area_xuacs";
        public const string xmgmt_area_XWireTap = "xmgmt_area_XWireTap";
        public const string xmgmt_area_XWireTapHash = "xmgmt_area_XWireTapHash";
        public const string xmgmt_area_XWireTapNicMgr = "xmgmt_area_XWireTapNicMgr";
        public const string xmgmt_area_XWireTapProdCons = "xmgmt_area_XWireTapProdCons";
        public const string xmgmt_default_target_settings = "xmgmt_default_target_settings";
        public const string xmgmt_ntevents = "xmgmt_ntevents";
        public const string xmgmt_target_ = "xmgmt_target_";
        public const string xmgmt_target_catalogwatcherlog = "xmgmt_target_catalogwatcherlog";
        public const string xmgmt_target_cleansermissingdata = "xmgmt_target_cleansermissingdata";
        public const string xmgmt_target_ctpTransactionServiceLog = "xmgmt_target_ctpTransactionServiceLog";
        public const string xmgmt_target_dmplog = "xmgmt_target_dmplog";
        public const string xmgmt_target_espengine = "xmgmt_target_espengine";
        public const string xmgmt_target_geofencelog = "xmgmt_target_geofencelog";
        public const string xmgmt_target_log = "xmgmt_target_log";
        public const string xmgmt_target_logcleanser = "xmgmt_target_logcleanser";
        public const string xmgmt_target_logcode = "xmgmt_target_logcode";
        public const string xmgmt_target_logcodewindows = "xmgmt_target_logcodewindows";
        public const string xmgmt_target_logdvd = "xmgmt_target_logdvd";
        public const string xmgmt_target_logwindows = "xmgmt_target_logwindows";
        public const string xmgmt_target_lua = "xmgmt_target_lua";
        public const string xmgmt_target_msglog = "xmgmt_target_msglog";
        public const string xmgmt_target_msnrraggregationlog = "xmgmt_target_msnrraggregationlog";
        public const string xmgmt_target_musicnetlog = "xmgmt_target_musicnetlog";
        public const string xmgmt_target_notlog = "xmgmt_target_notlog";
        public const string xmgmt_target_passportlog = "xmgmt_target_passportlog";
        public const string xmgmt_target_preslog = "xmgmt_target_preslog";
        public const string xmgmt_target_remote = "xmgmt_target_remote";
        public const string xmgmt_target_report = "xmgmt_target_report";
        public const string xmgmt_target_sgclientstats = "xmgmt_target_sgclientstats";
        public const string xmgmt_target_spslog = "xmgmt_target_spslog";
        public const string xmgmt_target_synccastlog = "xmgmt_target_synccastlog";
        public const string xmgmt_target_teamslog = "xmgmt_target_teamslog";
        public const string xmgmt_target_ticketlog = "xmgmt_target_ticketlog";
        public const string xmgmt_target_wmislog = "xmgmt_target_wmislog";
        public const string xmgmt_target_xdslog = "xmgmt_target_xdslog";
        public const string xmgmt_target_XomInstrumentationLog = "xmgmt_target_XomInstrumentationLog";
        public const string xmgmt_target_xsuppapiemaillog = "xmgmt_target_xsuppapiemaillog";
        public const string xmgmt_target_xsuppapilog = "xmgmt_target_xsuppapilog";
        public const string xmgmt_targets = "xmgmt_targets";
        public const string xmstv_accessInfoUri = "xmstv_accessInfoUri";
        public const string xmstv_crldp = "xmstv_crldp";
        public const string xmstv_issuerCertName = "xmstv_issuerCertName";
        public const string xmstv_lastCaRevocationTicks = "xmstv_lastCaRevocationTicks";
        public const string xmstv_maximumCertificatesAllowed = "xmstv_maximumCertificatesAllowed";
        public const string xmstv_subjectNameSuffix = "xmstv_subjectNameSuffix";
        public const string xrlscan_allowHead = "xrlscan_allowHead";
        public const string xrlutil_allowAlternateUrl = "xrlutil_allowAlternateUrl";
        public const string xsts_issuer_name = "xsts_issuer_name";
        public const string xsts_signing_cert_name = "xsts_signing_cert_name";
        public const string xsuppapi_extraLicensesIncrementBy = "xsuppapi_extraLicensesIncrementBy";
        public const string xsuppapi_extraLicensesMaximum = "xsuppapi_extraLicensesMaximum";
        public const string xsuppapi_FNCFormatString = "xsuppapi_FNCFormatString";
        public const string xsuppapi_FNCRegenMaxTries = "xsuppapi_FNCRegenMaxTries";
        public const string xsuppapi_Xbox1AccountFNCFlags = "xsuppapi_Xbox1AccountFNCFlags";
        public const string xsuppapi_XboxComAccountFNCFlags = "xsuppapi_XboxComAccountFNCFlags";
        public const string xsuppapi_XenonAccountGoldFNCFlags = "xsuppapi_XenonAccountGoldFNCFlags";
        public const string xsuppapi_XenonAccountSilverFNCFlags = "xsuppapi_XenonAccountSilverFNCFlags";
        public const string xsuppapi_ZuneAccountFNCFlags = "xsuppapi_ZuneAccountFNCFlags";
        public const string xtou_cacheDurationSeconds = "xtou_cacheDurationSeconds";
        public const string xuacs_allowClearSubscriptions = "xuacs_allowClearSubscriptions";
        public const string xuacs_allowDisableSubscription = "xuacs_allowDisableSubscription";
        public const string xuacs_allowGetNoAgeOut = "xuacs_allowGetNoAgeOut";
        public const string xuacs_allowSetUserAccountStatus = "xuacs_allowSetUserAccountStatus";
        public const string xuacs_allowSetUserSettings2 = "xuacs_allowSetUserSettings2";
        public const string xuacs_allowUncheckedRecovery = "xuacs_allowUncheckedRecovery";
        public const string xuacs_auditEnabled = "xuacs_auditEnabled";
        public const string xuacs_autoGenCC = "xuacs_autoGenCC";
        public const string xuacs_billingdecline_notificationcount = "xuacs_billingdecline_notificationcount";
        public const string xuacs_defaultGamercardReputation = "xuacs_defaultGamercardReputation";
        public const string xuacs_domain = "xuacs_domain";
        public const string xuacs_familyGoldAssignmentCoolDownWaitIntervalDays = "xuacs_familyGoldAssignmentCoolDownWaitIntervalDays";
        public const string xuacs_familyGoldAssignmentDistinctUsers = "xuacs_familyGoldAssignmentDistinctUsers";
        public const string xuacs_familyGoldAssignmentThrottlingWindowDays = "xuacs_familyGoldAssignmentThrottlingWindowDays";
        public const string xuacs_familyGoldChangeWaitIntervalHours = "xuacs_familyGoldChangeWaitIntervalHours";
        public const string xuacs_FamilyGoldConvertionRatio = "xuacs_FamilyGoldConvertionRatio";
        public const string xuacs_gamertagChangeWaitIntervalHours = "xuacs_gamertagChangeWaitIntervalHours";
        public const string xuacs_generateGamertagMinsToReserve = "xuacs_generateGamertagMinsToReserve";
        public const string xuacs_graduateUserPumpQueue = "xuacs_graduateUserPumpQueue";
        public const string xuacs_graduateUserQueuePumpIntervalSeconds = "xuacs_graduateUserQueuePumpIntervalSeconds";
        public const string xuacs_graduateUserQueuePumpRetryLimit = "xuacs_graduateUserQueuePumpRetryLimit";
        public const string xuacs_hijackingIntervalHours = "xuacs_hijackingIntervalHours";
        public const string xuacs_link_failureWindowMinutes = "xuacs_link_failureWindowMinutes";
        public const string xuacs_link_maxFailedAttempts = "xuacs_link_maxFailedAttempts";
        public const string xuacs_machineGamertagIntervalDays = "xuacs_machineGamertagIntervalDays";
        public const string xuacs_machineGamertagThreshold = "xuacs_machineGamertagThreshold";
        public const string xuacs_machinePassportIntervalDays = "xuacs_machinePassportIntervalDays";
        public const string xuacs_machinePassportThreshold = "xuacs_machinePassportThreshold";
        public const string xuacs_machineRecoveryIntervalDays = "xuacs_machineRecoveryIntervalDays";
        public const string xuacs_machineRecoveryThreshold = "xuacs_machineRecoveryThreshold";
        public const string xuacs_max_family_dependents = "xuacs_max_family_dependents";
        public const string xuacs_passport_generateddomain = "xuacs_passport_generateddomain";
        public const string xuacs_passport_generatedprefix = "xuacs_passport_generatedprefix";
        public const string xuacs_passportChangeWaitIntervalHours = "xuacs_passportChangeWaitIntervalHours";
        public const string xuacs_PassportCreateGeneratedRetries = "xuacs_PassportCreateGeneratedRetries";
        public const string xuacs_replaceUserPassportDaysBetween = "xuacs_replaceUserPassportDaysBetween";
        public const string xuacs_replaceUserPassportPumpQueue = "xuacs_replaceUserPassportPumpQueue";
        public const string xuacs_replaceUserPassportQueuePumpIntervalSeconds = "xuacs_replaceUserPassportQueuePumpIntervalSeconds";
        public const string xuacs_replaceUserPassportQueuePumpRetryLimit = "xuacs_replaceUserPassportQueuePumpRetryLimit";
        public const string xuacs_restore_failureWindowMinutes = "xuacs_restore_failureWindowMinutes";
        public const string xuacs_restore_maxFailedAttempts = "xuacs_restore_maxFailedAttempts";
        public const string xuacs_seedbasedGamertagDefault = "xuacs_seedbasedGamertagDefault";
        public const string xuacs_setNoAgeOutQueueIntervalSeconds = "xuacs_setNoAgeOutQueueIntervalSeconds";
        public const string xuacs_setNoAgeOutQueueRetryLimit = "xuacs_setNoAgeOutQueueRetryLimit";
        public const string xuacs_setNoAgeOutQueueStart = "xuacs_setNoAgeOutQueueStart";
        public const string xuacs_subscriptionNotificationWindowDays = "xuacs_subscriptionNotificationWindowDays";
        public const string xuacs_subscriptionTenureGracePeriodDays = "xuacs_subscriptionTenureGracePeriodDays";
        public const string xuacs_switchUserCountryAllowMultipleSubscriptions = "xuacs_switchUserCountryAllowMultipleSubscriptions";
        public const string xuacs_switchUserCountryConsiderExpiredSeconds = "xuacs_switchUserCountryConsiderExpiredSeconds";
        public const string xuacs_switchUserCountryDaysBetween = "xuacs_switchUserCountryDaysBetween";
        public const string xuacs_switchUserCountryMigrateAccountOfferId = "xuacs_switchUserCountryMigrateAccountOfferId";
        public const string xuacs_switchUserCountryPumpQueue = "xuacs_switchUserCountryPumpQueue";
        public const string xuacs_switchUserCountryQueuePumpIntervalSeconds = "xuacs_switchUserCountryQueuePumpIntervalSeconds";
        public const string xuacs_switchUserCountryRetryTimeoutsImmediately = "xuacs_switchUserCountryRetryTimeoutsImmediately";
        public const string xuacs_switchUserPassportDaysBetween = "xuacs_switchUserPassportDaysBetween";
        public const string xuacs_switchUserPassportPumpQueue = "xuacs_switchUserPassportPumpQueue";
        public const string xuacs_switchUserPassportQueuePumpIntervalSeconds = "xuacs_switchUserPassportQueuePumpIntervalSeconds";
        public const string xuacs_switchUserPassportQueuePumpRetryLimit = "xuacs_switchUserPassportQueuePumpRetryLimit";
        public const string xuacs_trialSubscriptionNotificationWindowDays = "xuacs_trialSubscriptionNotificationWindowDays";
        public const string xuacs_userDateWindowForThrottling = "xuacs_userDateWindowForThrottling";
        public const string xuacs_userGamertagIntervalDays = "xuacs_userGamertagIntervalDays";
        public const string xuacs_userGamertagThreshold = "xuacs_userGamertagThreshold";
        public const string xuacs_userNumberOfAccountsPerMachineId = "xuacs_userNumberOfAccountsPerMachineId";
        public const string xuacs_userPassportIntervalDays = "xuacs_userPassportIntervalDays";
        public const string xuacs_userPassportThreshold = "xuacs_userPassportThreshold";
        public const string xuacs_userRecoveryIntervalDays = "xuacs_userRecoveryIntervalDays";
        public const string xuacs_userRecoveryThreshold = "xuacs_userRecoveryThreshold";
        public const string xuacs_WelcomeToXboxLiveMessageForGeneratedAccount = "xuacs_WelcomeToXboxLiveMessageForGeneratedAccount";
        public const string xuacs_xonwatch_creditCard = "xuacs_xonwatch_creditCard";
        public const string xuacs_xonwatch_ips = "xuacs_xonwatch_ips";
        public const string xuacs_xonwatch_voucher = "xuacs_xonwatch_voucher";

        // An array used by the SettingChangeFilter defined by the config library. Items not in this array will not have changes
        // to the settings data in NPDB propigated into the Config class' caches and will not be offered to the Config client code.
        // Add a dynamic="true" attribute to a setting element in the configItems.xml file to have that setting automatically included in this array.
          
        public static string[] DynamicSettings = new string[]
        {
  
               "aainfo_xbancExpirationInSeconds",
               "aamodule_antidosBanTimeInSeconds",
               "aamodule_antidosBlockingThreshold",
               "aamodule_antidosMaxRecordsToTrack",
               "aamodule_antidosThrottlingThreshold",
               "aamodule_antidosTrackingThreshold",
               "aamodule_ignoreHost",
               "aamodule_Rps_site",
               "aamodule_sts_deviceId_cert_subject_prefix",
               "aamodule_useLoadBalancerSslHeaders",
               "abch_fastFailBlockIntervalSeconds",
               "abch_fastFailTimeoutThresholdCount",
               "abch_fastFailTimeoutTimespanSeconds",
               "acceleration_context_duration_alert_limit",
               "acceleration_fastFailBlockIntervalSeconds",
               "acceleration_fastFailTimeoutThresholdCount",
               "acceleration_fastFailTimeoutTimespanSeconds",
               "acceleration_heartbeat_interval",
               "acceleration_localCacheItemDuration",
               "acceleration_localCacheMaxSize",
               "acceleration_low_water_data_storage_bytes",
               "acceleration_notificationPollInterval",
               "acceleration_record_maintenance_period",
               "acceleration_replyTimeout",
               "acceleration_total_data_storage_bytes",
               "authsg_allowlistheadersincoming",
               "authsg_allowlistheadersoutgoing",
               "authsg_sslCertSubject",
               "authsg_timeoutInSeconds",
               "authsg_whitelistheaders",
               "bdk_auditEnabled",
               "bif_AllowBehaviorInjections",
               "billing_activateTokenTimeout",
               "billing_activateTokenTimeout_LiveService",
               "billing_activateTokenTimeout_Xbox1",
               "billing_addCommentTimeout",
               "billing_addCommentTimeout_LiveService",
               "billing_addCommentTimeout_Xbox1",
               "billing_addPaymentInstrumentTimeout",
               "billing_addPaymentInstrumentTimeout_LiveService",
               "billing_addPaymentInstrumentTimeout_Xbox1",
               "billing_addRoleAssignmentTimeout",
               "billing_addRoleAssignmentTimeout_LiveService",
               "billing_addRoleAssignmentTimeout_Xbox1",
               "billing_addViolationTimeout",
               "billing_addViolationTimeout_LiveService",
               "billing_addViolationTimeout_Xbox1",
               "billing_allowEditorialPurchasesAsZeroPoints",
               "billing_allowFakeActivationCode",
               "billing_allowInjectedScsErrorInRequest",
               "billing_allowUrlOverrideInRequest",
               "billing_bdkUrl",
               "billing_calculateTaxTimeout",
               "billing_calculateTaxTimeout_LiveService",
               "billing_calculateTaxTimeout_Xbox1",
               "billing_cancelSubscriptionTimeout",
               "billing_cancelSubscriptionTimeout_LiveService",
               "billing_cancelSubscriptionTimeout_Xbox1",
               "billing_checkProvisioningStatusTimeout",
               "billing_checkProvisioningStatusTimeout_LiveService",
               "billing_checkProvisioningStatusTimeout_Xbox1",
               "billing_closeBalanceTimeout",
               "billing_connectionLimit",
               "billing_connectToBilling",
               "billing_convertSubscriptionExTimeout",
               "billing_convertSubscriptionExTimeout_LiveService",
               "billing_convertSubscriptionExTimeout_Xbox1",
               "billing_convertSubscriptionTimeout",
               "billing_convertSubscriptionTimeout_LiveService",
               "billing_convertSubscriptionTimeout_Xbox1",
               "billing_createAccountTimeout",
               "billing_createAccountTimeout_LiveService",
               "billing_createAccountTimeout_Xbox1",
               "billing_creditPaymentInstrumentExTimeout",
               "billing_creditPaymentInstrumentTimeout",
               "billing_ctpAllowUrlOverride",
               "billing_ctpconnectbilling",
               "billing_ctpJoinSubscriptionTimeoutSeconds",
               "billing_ctpMigrateAccountTimeoutSeconds",
               "billing_ctppurchase_roundboundarymonths",
               "billing_ctpPurchaseTransactionServiceTimeoutSeconds",
               "billing_ctpPurchaseTransactionServiceUrl",
               "billing_ctpTenantName",
               "billing_deprovisionServicesTimeout",
               "billing_deprovisionServicesTimeout_LiveService",
               "billing_deprovisionServicesTimeout_Xbox1",
               "billing_familyGoldLimit",
               "billing_getAccountIdFromAdminPUIDTimeout",
               "billing_getAccountIdFromAdminPUIDTimeout_LiveService",
               "billing_getAccountIdFromAdminPUIDTimeout_Xbox1",
               "billing_getAccountInfoTimeout",
               "billing_getAccountInfoTimeout_LiveService",
               "billing_getAccountInfoTimeout_Xbox1",
               "billing_getCommentsTimeout",
               "billing_getCommentsTimeout_LiveService",
               "billing_getCommentsTimeout_Xbox1",
               "billing_getEligibleOfferingsTimeout",
               "billing_getEligibleOfferingsTimeout_LiveService",
               "billing_getEligibleOfferingsTimeout_Xbox1",
               "billing_getKeyTimeout",
               "billing_getKeyTimeout_LiveService",
               "billing_getKeyTimeout_Xbox1",
               "billing_getPartnerConfigurationTimeout",
               "billing_getPartnerConfigurationTimeout_LiveService",
               "billing_getPartnerConfigurationTimeout_Xbox1",
               "billing_getPaymentInstrumentsExTimeout",
               "billing_getPaymentInstrumentsExTimeout_LiveService",
               "billing_getPaymentInstrumentsExTimeout_Xbox1",
               "billing_getPaymentInstrumentsTimeout",
               "billing_getPaymentInstrumentsTimeout_LiveService",
               "billing_getPaymentInstrumentsTimeout_Xbox1",
               "billing_getPermitsForObjectIdTimeout",
               "billing_getPermitsForObjectIdTimeout_LiveService",
               "billing_getPermitsForObjectIdTimeout_Xbox1",
               "billing_getSubscriptionStatusTimeout",
               "billing_getSubscriptionStatusTimeout_LiveService",
               "billing_getSubscriptionStatusTimeout_Xbox1",
               "billing_getSubscriptionsTimeout",
               "billing_getSubscriptionsTimeout_LiveService",
               "billing_getSubscriptionsTimeout_Xbox1",
               "billing_getTokenInfoExTimeout",
               "billing_getTokenInfoExTimeout_LiveService",
               "billing_getTokenInfoExTimeout_Xbox1",
               "billing_initializeCTPWrapper",
               "billing_loadTokenInstanceTimeout",
               "billing_loadTokenInstanceTimeout_LiveService",
               "billing_loadTokenInstanceTimeout_Xbox1",
               "billing_maxEditorialPurchasesAsZeroPointsPerMinute",
               "billing_maxTrialCount",
               "billing_migrateOfferTimeout",
               "billing_migrateOfferTimeout_LiveService",
               "billing_migrateOfferTimeout_Xbox1",
               "billing_migrationOfferId",
               "billing_newContentWindow",
               "billing_offsetOrderCommentInfoCommentCode",
               "billing_offsetOrderFinancialReportingCode",
               "billing_offsetOrderTimeout",
               "billing_offsetOrderTimeout_LiveService",
               "billing_offsetOrderTimeout_Xbox1",
               "billing_provisionServicesTimeout",
               "billing_provisionServicesTimeout_LiveService",
               "billing_provisionServicesTimeout_Xbox1",
               "billing_pumpUserBillingInfoQueue",
               "billing_pumpUserBillingInfoQueueInterval",
               "billing_purchaseItemTimeout",
               "billing_purchaseItemTimeout_LiveService",
               "billing_purchaseItemTimeout_Xbox1",
               "billing_purchaseOfferingExTimeout",
               "billing_purchaseOfferingExTimeout_LiveService",
               "billing_purchaseOfferingExTimeout_Xbox1",
               "billing_purchaseOfferingTimeout",
               "billing_purchaseOfferingTimeout_LiveService",
               "billing_purchaseOfferingTimeout_Xbox1",
               "billing_queueUserBillingInfo",
               "billing_reinstateSubscriptionTimeout",
               "billing_reinstateSubscriptionTimeout_LiveService",
               "billing_reinstateSubscriptionTimeout_Xbox1",
               "billing_removePaymentInstrumentTimeout",
               "billing_removePaymentInstrumentTimeout_LiveService",
               "billing_removePaymentInstrumentTimeout_Xbox1",
               "billing_removeRoleAssignmentTimeout",
               "billing_removeRoleAssignmentTimeout_LiveService",
               "billing_removeRoleAssignmentTimeout_Xbox1",
               "billing_removeViolationTimeout",
               "billing_removeViolationTimeout_LiveService",
               "billing_removeViolationTimeout_Xbox1",
               "billing_scsSourcePartnerId",
               "billing_setPartnerConfigurationTimeout",
               "billing_setPartnerConfigurationTimeout_LiveService",
               "billing_setPartnerConfigurationTimeout_Xbox1",
               "billing_settleBalanceTimeout",
               "billing_settleBalanceTimeout_LiveService",
               "billing_settleBalanceTimeout_Xbox1",
               "billing_stopPaymentsTimeout",
               "billing_submitOrderTimeout",
               "billing_submitOrderTimeout_LiveService",
               "billing_submitOrderTimeout_Xbox1",
               "billing_switchPaymentInstrumentsTimeout",
               "billing_switchPaymentInstrumentsTimeout_LiveService",
               "billing_switchPaymentInstrumentsTimeout_Xbox1",
               "billing_testConnectionTimeout",
               "billing_testConnectionTimeout_LiveService",
               "billing_testConnectionTimeout_Xbox1",
               "billing_timeout",
               "billing_timeoutBlockInterval",
               "billing_transferBalanceTimeout",
               "billing_transferBalanceTimeout_LiveService",
               "billing_transferBalanceTimeout_Xbox1",
               "billing_updateAccountInfoTimeout",
               "billing_updateAccountInfoTimeout_LiveService",
               "billing_updateAccountInfoTimeout_Xbox1",
               "billing_updatePaymentInstrumentInfoTimeout",
               "billing_updatePaymentInstrumentInfoTimeout_LiveService",
               "billing_updatePaymentInstrumentInfoTimeout_Xbox1",
               "billing_updateSubscriptionInfoTimeout",
               "billing_updateSubscriptionInfoTimeout_LiveService",
               "billing_updateSubscriptionInfoTimeout_Xbox1",
               "billing_useCatalogSubscriptionOffers",
               "billing_validateProvisioningDataTimeout",
               "billing_validateProvisioningDataTimeout_LiveService",
               "billing_validateProvisioningDataTimeout_Xbox1",
               "casvc_genericSslIssuerName",
               "casvc_oscarIssuerName",
               "catalog_activeFECatalogDBSearchVirtualInterface",
               "catalog_activeFECatalogDBZuneVirtualInterface",
               "catalog_appMediaTypes",
               "catalog_consumableMediaTypes",
               "catalog_editorial_ips0",
               "catalog_editorial_ips1",
               "catalog_editorial_ips2",
               "catalog_editorial_priv0",
               "catalog_editorial_priv1",
               "catalog_editorial_priv2",
               "catalog_editorial_time0",
               "catalog_editorial_time1",
               "catalog_editorial_time2",
               "catalog_gameMediaTypes",
               "catalog_musicMediaTypes",
               "catalog_pointsBundleMediaTypes",
               "catalog_repurchasableMediaTypes",
               "catalog_subscriptionMediaTypes",
               "catalog_videoMediaTypes",
               "catalogwatcher_azure_connection_string",
               "catalogwatcher_azure_connection_string_speech",
               "catalogwatcher_azure_feed_prefix",
               "catalogwatcher_azure_feed_prefix_speech",
               "catalogwatcher_azure_feed_suffix",
               "catalogwatcher_azure_feed_suffix_speech",
               "catalogwatcher_azure_storage_blob_format_date_part",
               "catalogwatcher_azure_storage_blob_format_delta",
               "catalogwatcher_azure_storage_blob_format_delta_speech",
               "catalogwatcher_azure_storage_blob_format_full",
               "catalogwatcher_azure_storage_blob_format_full_speech",
               "catalogwatcher_azure_storage_container",
               "catalogwatcher_azure_storage_container_speech",
               "catalogwatcher_azure_storage_max_documents_per_batch",
               "catalogwatcher_azure_storage_max_documents_per_batch_speech",
               "catalogwatcher_commands_timeout_in_secs",
               "catalogwatcher_extractor_timeout_in_secs",
               "catalogwatcher_fast_esp_collection_name",
               "catalogwatcher_fast_esp_ingestion_port",
               "catalogwatcher_fast_esp_max_document_size",
               "catalogwatcher_fast_esp_max_documents_per_batch",
               "catalogwatcher_fast_esp_virtual_collection_name",
               "catalogwatcher_fast_wait_for_indexing",
               "catalogwatcher_media_extractor_batch_size",
               "catalogwatcher_media_extractor_version",
               "catalogwatcher_perform_and_log_validation_on_error",
               "catalogwatcher_producer_consumer_media_max_queue_size",
               "catalogwatcher_producer_consumer_speech_max_queue_size",
               "catalogwatcher_producer_consumer_video_max_queue_size",
               "catalogwatcher_speech_extractor_batch_size",
               "catalogwatcher_speech_extractor_timeout_in_secs",
               "catalogwatcher_speech_extractor_version",
               "catalogwatcher_video_document_builder_firstpartyprovider",
               "catalogwatcher_video_extractor_batch_size",
               "catalogwatcher_video_extractor_timeout_in_secs",
               "clean_clip_delete_window_minute",
               "cleanser_clientDeadSec",
               "cleanser_EtxEventTarget",
               "cleanser_fdbReconnectIntervalSec",
               "cleanser_watchDogTimerIntervalSec",
               "cleanser_XomFileTarget",
               "community_ownerNotifyCacheExpirySeconds",
               "compPlugins_allowClientResultsSubmissions",
               "compPlugins_allowTimeAdjustment",
               "cron_deleteCompletedJobs",
               "cron_jobCheckInterval",
               "cron_load_job_max_sleep_time_milliseconds",
               "cron_requestThreads",
               "cron_retryInterval",
               "crux_allowTestAddPoints",
               "crux_allowTestCreateAccount",
               "crux_MusicNetAESKeyType",
               "crux_MusicNetAESKeyVer",
               "crux_MusicNetTokenMagicString",
               "crux_MusicNetTokenSaltLen",
               "crux_passportSiteAddress",
               "crux_useMusicNetForProvisioning",
               "crux_VODLicenseWindowInMinutes",
               "CTPPurchase_fastFailMaxThreshold",
               "CTPPurchase_fastFailMinThreshold",
               "CTPPurchase_fastFailThrottling",
               "CTPPurchase_fastFailWindow",
               "dmp_addPromotionalBalanceMaxAttempts",
               "dmp_addPromotionalBalanceTimeoutSeconds",
               "dmp_allowUrlOverride",
               "dmp_auditEnabled",
               "dmp_autoRegisterUsers",
               "dmp_blacklistBlockIntervalSeconds",
               "dmp_blacklistTimeoutThresholdCount",
               "dmp_blacklistTimeoutTimespanSeconds",
               "dmp_cancelPurchaseItemMaxAttempts",
               "dmp_cancelPurchaseItemTimeoutSeconds",
               "dmp_clientCertSubject",
               "Dmp_fastFailMaxThreshold",
               "Dmp_fastFailMinThreshold",
               "Dmp_fastFailWindow",
               "dmp_getBalanceDetailsMaxAttempts",
               "dmp_getBalanceDetailsTimeoutSeconds",
               "dmp_getBalanceMaxAttempts",
               "dmp_getBalanceTimeoutSeconds",
               "dmp_maxAcquisitionTitleLength",
               "dmp_maxItemCategoryLength",
               "dmp_maxItemTitleLength",
               "dmp_maxPointsBalance",
               "dmp_pumpPurchasesQueue",
               "dmp_pumpRewardsQueue",
               "dmp_purchaseItemMaxAttempts",
               "dmp_purchaseItemTimeoutSeconds",
               "dmp_purchaseTransactionConsiderFailedSeconds",
               "dmp_purchaseTransactionExpiredSeconds",
               "dmp_queuePumpIntervalSeconds",
               "dmp_registerUserMaxAttempts",
               "dmp_registerUserTimeoutSeconds",
               "dmp_rewardTransactionExpiredSeconds",
               "dmp_tenantID",
               "dmp_transactionUrl",
               "dmp_transferBalanceMaxAttempts",
               "dmp_transferBalanceTimeoutSeconds",
               "dmp_transferPointsTimeoutSeconds",
               "DmpUps_fastFailMaxThreshold",
               "DmpUps_fastFailMinThreshold",
               "DmpUps_fastFailWindow",
               "etx_default_header_version",
               "fastEsp_allow_debug_xslt",
               "fastEsp_persist_connection_in_secs",
               "fastEsp_use_result_views",
               "fastfail_bucketCount",
               "fastfail_disableThrottling",
               "feedback_coeffBias",
               "feedback_coeffFudgeFactor",
               "feedback_coeffNegativeReview",
               "feedback_coeffPositiveReview",
               "feedback_coeffRange",
               "feedback_coeffSlope",
               "feedback_maxComplaintType",
               "feedback_maxFeedbackTypes",
               "feedback_maxReviewType",
               "feedback_minFeedbackServiceType",
               "feedback_ratingDecayFactor",
               "feedback_ratingDecayFloor",
               "feedback_reviewIgnoreThreshold",
               "finbus_certificateSubject",
               "finbus_clientPartnerId",
               "finbus_closeTimeout",
               "finbus_endpointAddress",
               "finbus_fastFailMaxThreshold",
               "finbus_fastFailMinThreshold",
               "finbus_fastFailWindow",
               "finbus_getPendingItemsMaxItems",
               "finbus_ignoreSslPolicyErrors",
               "finbus_maxActiveRequests",
               "finbus_maxBufferPoolSize",
               "finbus_maxBufferSize",
               "finbus_maxConnections",
               "finbus_maxReceivedMessageSize",
               "finbus_openTimeout",
               "finbus_pumpQueue",
               "finbus_queuePumpIntervalSeconds",
               "finbus_receiveTimeout",
               "finbus_sendTimeout",
               "finbus_throttleWaitMilliseconds",
               "finbus_transactionConsiderFailureSeconds",
               "finbus_transactionExpiredSeconds",
               "fse_bookmarkDaysFloor",
               "fse_bookmarkDaysThreshold",
               "fse_bookmarkHoursFloor",
               "fse_bookmarkHoursThreshold",
               "fse_bookmarkMinutesFloor",
               "fse_bookmarkMinutesThreshold",
               "fse_configChange",
               "fse_reservationSeconds",
               "fse_reservationWaitSeconds",
               "fse_reservationWaitSecondsMaximum",
               "geofencing_allowAccessOnGeoInfoExceptions",
               "geofencing_allowAccessOnGeoInfoNulls",
               "geofencing_maximumDaysBetweenGeoDbUpdate",
               "geofencing_offerGeoFencingEnabled",
               "geofencing_pathToGeoDb",
               "geofencing_videoGeoFencingEnabled",
               "global_protocolVersion",
               "healthcheck_executionPeriodInSeconds",
               "kdcsvc_askdc_DoS_cacheTimeMillis",
               "kdcsvc_askdc_DoS_tooSoonTimeMillis",
               "kdcsvc_askdc_DoS2_blockingTime",
               "kdcsvc_askdc_DoS2_enabled",
               "kdcsvc_askdc_DoS2_interval",
               "kdcsvc_askdc_DoS2_maxRequests",
               "kdcsvc_askdc_echo_enabled",
               "kdcsvc_askdc_echo_lifetimeInSeconds",
               "kdcsvc_askdc_keyVersion",
               "kdcsvc_askdc_machine_allowLegacyKey",
               "kdcsvc_askdc_timeSkewSeconds",
               "kdcsvc_core_ATQThreads",
               "kdcsvc_core_ATQThreadsPerProc",
               "kdcsvc_core_Rps_lifetimeInSeconds",
               "kdcsvc_core_Rps_roamingProfileSite",
               "kdcsvc_managed_command_timeout",
               "kdcsvc_xkdc_allowUnknownVersion",
               "kdcsvc_xkdc_cacheLifeTimeInSeconds",
               "kdcsvc_xkdc_DoS2_blockingTime",
               "kdcsvc_xkdc_DoS2_enabled",
               "kdcsvc_xkdc_DoS2_interval",
               "kdcsvc_xkdc_DoS2_maxRequests",
               "kdcsvc_xkdc_enableUserMachineTrust",
               "kdcsvc_xkdc_enforceClientVersion",
               "kdcsvc_xkdc_ignoreDuplicateRequests",
               "kdcsvc_xkdc_RequestCache_enabled",
               "kdcsvc_xkdc_RequestCache_lifetimeInSeconds",
               "kdcsvc_xkdc_timeSkewSeconds",
               "kdcsvc_xkdc_userAuthorizationBackwardsCompatibility",
               "kdcsvc_xmacs_acceptDevKits",
               "kdcsvc_xmacs_consoleExceptionList",
               "kdcsvc_xmacs_consoleTypeMask",
               "kdcsvc_xmacs_DoS2_blockingTime",
               "kdcsvc_xmacs_DoS2_enabled",
               "kdcsvc_xmacs_DoS2_interval",
               "kdcsvc_xmacs_DoS2_maxRequests",
               "kdcsvc_xmacs_DOSStage1CacheTimeout",
               "kdcsvc_xmacs_DOSStage2CacheTimeout",
               "kdcsvc_xmacs_hashListPercentageWarning",
               "kdcsvc_xmacs_keyEncryptionKeyVersion",
               "kdcsvc_xmacs_LimitedPcTokens",
               "kdcsvc_xmacs_maxAllowancePerHour",
               "kdcsvc_xmacs_PUIDBlockSize",
               "kdcsvc_xmacs_Rps_site",
               "kdcsvc_xmacs_timeSkewSeconds",
               "kdcsvc_xmacs_use_xcrypto",
               "Lists_ConfigChange",
               "Lists_ValidateXmlMode",
               "livecache_errorResultTTL",
               "livecache_forwardRetryInterval",
               "livecache_lastModified",
               "livecache_maxHeaderCollectionCount",
               "livecache_MaxRequestRatePerUser",
               "livecache_serviceEnabled",
               "livecache_UserLimitInMinutes",
               "livecache_UserLimitRandMinutes",
               "livecontent_sites",
               "liveinfo_clientconfiglimit",
               "liveoffer_ContentCheckMode",
               "logCollectorModule_badDigestResponseCode",
               "logCollectorModule_returnFixedResponseCodeForAllCalls",
               "lspfd_databaseCachingEnabled",
               "lspfd_fastFailBlockIntervalSeconds",
               "lspfd_fastFailTimeoutThresholdCount",
               "lspfd_fastFailTimeoutTimespanSeconds",
               "MasterKey_currentEncryptKeyVersion",
               "mix_default_LeaderBoardServer",
               "mix_default_MatchServer",
               "mix_productMgmt_imageCleanup",
               "mix_titleMgmt_kdcReloadTimeout",
               "mix_titlemgmt_liveconnectdbhost",
               "mix_wcfMaxReceivedMsgSize",
               "mixsettingsmanagement_etx_vortex_mgmt_timeout_ms",
               "msnrr_allowUrlOverride",
               "msnrr_failFastBlockIntervalSeconds",
               "msnrr_failFastThresholdCount",
               "msnrr_failFastThresholdIntervalSeconds",
               "msnrr_getRatingAveragesTimeoutSeconds",
               "msnrr_getRatingByUserWithAverageTimeoutSeconds",
               "msnrr_ignorefdrequests",
               "msnrr_saveRatingTimeoutSeconds",
               "msnrr_serviceAggregatorUrl",
               "msnrr_serviceSingleRatingUrl",
               "msnrr_testContentType",
               "msnrr_testUserPuid",
               "musicnet_addSubscriptionOfferTimeoutSeconds",
               "musicnet_addTrialSubscriptionOfferTimeoutSeconds",
               "musicnet_allowUrlOverride",
               "musicnet_apiMaxRetryAttempts",
               "musicnet_auditEnabled",
               "musicnet_cancelSubscriptionOfferTimeoutSeconds",
               "musicnet_closeAccountTimeoutSeconds",
               "musicnet_createAccountTimeoutSeconds",
               "musicnet_dmpPurchaseGlobalMusicCampaignID",
               "musicnet_dmpPurchaseGlobalMusicSKU",
               "musicnet_dmpPurchaseMusicAlbumCategory",
               "musicnet_dmpPurchaseMusicTrackCategory",
               "musicnet_dmpPurchaseTitleArtistFormatString",
               "musicnet_downgradeSubscriptionOfferTimeoutSeconds",
               "musicnet_endTrialSubscriptionOfferTimeoutSeconds",
               "musicnet_failFastBlockIntervalSeconds",
               "musicnet_failFastThresholdCount",
               "musicnet_failFastThresholdIntervalSeconds",
               "musicnet_getServiceConfigurationTimeoutSeconds",
               "musicnet_getServiceConfigurationUrl",
               "musicnet_offerIdMusicNetSkuOverrides",
               "musicnet_pumpPurchasesQueue",
               "musicnet_purchaseAssetsTimeoutSeconds",
               "musicnet_purchaseTransactionConsiderFailedSeconds",
               "musicnet_purchaseTransactionExpiredSeconds",
               "musicnet_queuePumpIntervalSeconds",
               "musicnet_resumeAccountTimeoutSeconds",
               "musicnet_retailerID",
               "musicnet_subscriptionSku",
               "musicnet_suspendAccountTimeoutSeconds",
               "musicnet_transferPurchaseDBEntitlementsTimeoutSeconds",
               "musicnet_trialSubscriptionSku",
               "musicnet_upgradeSubscriptionOfferTimeoutSeconds",
               "nameResolver_ruleExpirationHours",
               "NotificationCache_fastFailBlockIntervalSeconds",
               "NotificationCache_fastFailTimeoutThresholdCount",
               "NotificationCache_fastFailTimeoutTimespanSeconds",
               "NotificationCache_replyTimeout",
               "passport_blacklistBlockIntervalSeconds",
               "passport_blacklistTimeoutThresholdCount",
               "passport_blacklistTimeoutTimespanSeconds",
               "passport_partnerCallTimeoutSeconds",
               "passport_publicKeyCert",
               "PassportCreation_fastFailMaxThreshold",
               "PassportCreation_fastFailMinThreshold",
               "PassportCreation_fastFailWindow",
               "PassportCredentials_fastFailMaxThreshold",
               "PassportCredentials_fastFailMinThreshold",
               "PassportCredentials_fastFailWindow",
               "PassportLogin_fastFailMaxThreshold",
               "PassportLogin_fastFailMinThreshold",
               "PassportLogin_fastFailWindow",
               "presence_AffiliatesAvoidingMeListSize",
               "presence_AffiliatesCompletedGameListSize",
               "presence_AffiliatesEncounteredListSize",
               "presence_AffiliatesFavoritesListSize",
               "presence_AffiliatesNegativeFeedbackListSize",
               "presence_AffiliatesPositiveFeedbackListSize",
               "presence_BucketReloadDelay",
               "presence_ConcurrentSQLThreads",
               "presence_ContextDurationAlertLimit",
               "presence_DeadSgOnFailedQVal",
               "presence_EnableRichPresence",
               "presence_ExpirationCheckInterval",
               "presence_HeartbeatDelay",
               "presence_IdleQValsCheck",
               "presence_MaxFriends",
               "presence_MaxNumPoolBuffers",
               "presence_MaxPresenceUsers",
               "presence_MaxQValsPerHeartbeat",
               "presence_MaxRichPresenceBytes",
               "presence_MessageTimeout",
               "presence_MessageTypeExpiration",
               "presence_MessagingDailyRecipients",
               "presence_MessagingDailySends",
               "presence_NumSQLThreads",
               "presence_PoolBufferSize",
               "presence_PresUserCleanupDelay",
               "presence_pubsubEventTimeout",
               "presence_pubsubEventUrl",
               "presence_pubsubNotificationEnabled",
               "presence_QueryAffiliatesOkToPeerSubscribe",
               "presence_QValRetryDelays",
               "presence_RichPresenceDebug",
               "presence_SGIndexSize",
               "presence_StartNumPoolBuffers",
               "presence_StateBitsNotifyWhitelist",
               "presence_StoreStateInVelocity",
               "presence_UserIndexSize",
               "presence_ValidMessageTypes",
               "presence_WebUserTimeout",
               "presence_WelcomeToNewConsoleMessage",
               "presence_WelcomeToXboxLiveMessage",
               "presence_XBoxIndexSize",
               "presence_XonWatchIPs",
               "PresenceCache_fastFailBlockIntervalSeconds",
               "PresenceCache_fastFailTimeoutThresholdCount",
               "PresenceCache_fastFailTimeoutTimespanSeconds",
               "PresenceCache_replyTimeout",
               "ProfileCache_fastFailBlockIntervalSeconds",
               "ProfileCache_fastFailTimeoutThresholdCount",
               "ProfileCache_fastFailTimeoutTimespanSeconds",
               "ProfileCache_replyTimeout",
               "PubSubEvent_fastFailBlockIntervalSeconds",
               "PubSubEvent_fastFailTimeoutThresholdCount",
               "PubSubEvent_fastFailTimeoutTimespanSeconds",
               "query_enableTitleLog",
               "query_LspBackcompTitles",
               "ratings_aggregate_use_ventura",
               "ratings_aggregate_ventura_listIdRegex",
               "ratings_use_msnrr",
               "ratings_use_ventura",
               "scs_blacklistBlockIntervalSeconds",
               "scs_blacklistTimeoutThresholdCount",
               "scs_blacklistTimeoutTimespanSeconds",
               "scs_pumpPurchaseItemQueue",
               "scs_purchaseItemTransactionConsiderFailedSeconds",
               "scs_purchaseItemTransactionExpiredSeconds",
               "scs_queuePumpIntervalSeconds",
               "SCSCreditCard_fastFailMaxThreshold",
               "SCSCreditCard_fastFailMinThreshold",
               "SCSCreditCard_fastFailWindow",
               "SCSNonCreditCard_fastFailMaxThreshold",
               "SCSNonCreditCard_fastFailMinThreshold",
               "SCSNonCreditCard_fastFailWindow",
               "sg_AesMinClientVersionPc",
               "sg_AesMinClientVersionXbox360",
               "sg_AesProtocolEnabled",
               "sg_ArpNegativeTimeoutInSeconds",
               "sg_ArpPositiveTimeoutInSeconds",
               "sg_ArpRequestRetries",
               "sg_ArpRexmitTimeoutInSeconds",
               "sg_ChalHeartbeatTimeoutInSeconds",
               "sg_DesKeySize",
               "sg_DnsRefreshFailureIntervalInSeconds",
               "sg_DnsRefreshIntervalInMinutes",
               "sg_DvdChalShiftIntervalInSeconds",
               "sg_EnableChallengeResponse",
               "sg_HashTableOverheadInPercent",
               "sg_IpHdrTos",
               "sg_IpHdrTtl",
               "sg_KerberosApReqDeltaInMinutes",
               "sg_KeyExBlockIntervalInSeconds",
               "sg_KeyExDontSendIcmp",
               "sg_KeyExIcmpVip",
               "sg_KeyExMinRetryInMs",
               "sg_KeyExXbToSgInitMinSize",
               "sg_LogClientUpdates",
               "sg_LuaStateTableSize",
               "sg_NatDetectionDisconnectInSeconds",
               "sg_NotifyBatchIntervalInSeconds",
               "sg_SgToXbChallengePeriodInSeconds",
               "sg_SgToXbKeyExTimeoutInSeconds",
               "sg_SgToXbPulseTimeoutInSeconds",
               "sg_SgToXbScanFrequencyInSeconds",
               "sg_SgToXbTimeoutInSeconds",
               "sg_SpiFlow",
               "sg_SpiFlowDataLimit",
               "sg_SpiWatchdogTimeoutInSeconds",
               "sg_StatsConfidenceLimitInClients",
               "sg_StatsDisconnectSigmaInterval",
               "sg_StatsHistoryInMs",
               "sg_StatsPenaltyTimeInSeconds",
               "sg_StatsRefreshFrequencyInSeconds",
               "sg_StatsReportIntervalInSeconds",
               "sg_StatsWarningSigmaInterval",
               "sg_WiretapTimeoutInMinutes",
               "sg_XbToSgChallengeAckInSeconds",
               "sg_XbToSgChallengeTimeoutInSeconds",
               "sg_XbToSgPulseTimeoutInSeconds",
               "sg_XbToSgReplayWindow",
               "sg_XbToSgTimeoutInSeconds",
               "sginfo_maxRetries",
               "sginfo_retrieveForFlowToken",
               "sginfo_supportedHttpAuthDataVersion",
               "sginfo_timeout",
               "sginfo_useOldProtocol",
               "sginfo_verifyAuth",
               "sginfo_verifyTestTitleVersion",
               "signature_crlRevocationMode",
               "signature_digestReloadInterval",
               "signature_licenseTransferMinDaysToRestart",
               "signature_licenseTransferTimeoutInMinutes",
               "signature_machineReloadInterval",
               "signature_serviceKeyType",
               "signature_serviceKeyVersion",
               "signature_titleReloadInterval",
               "signature_userReloadInterval",
               "signature_validateCertificateValidUntilMinutes",
               "SocialCache_BulkGetBatchMaxSize",
               "SocialCache_CacheEntryExpirationTimeout",
               "SocialCache_fastFailBlockIntervalSeconds",
               "SocialCache_fastFailTimeoutThresholdCount",
               "SocialCache_fastFailTimeoutTimespanSeconds",
               "SocialCache_MaxMessageBytes",
               "SocialCache_MaxObjectsPerMessage",
               "SocialCache_replyTimeoutMS",
               "SocialCache_SocketBufferSize",
               "stats_AllowAlternateDestination",
               "stats_allowTitleReset",
               "stats_allowUnverifiedWrite",
               "stats_dbMaxRetry",
               "stats_dbRetryInteval",
               "stats_debugPuid",
               "stats_enableCertificationMode",
               "stats_enableTitlePerfCounters",
               "stats_trackCountersPerLb",
               "storage_xbancCacheTimeOut",
               "storageFD_allowZeroUserPuidsFromInternet",
               "storageFD_httpCacheHeader",
               "storageFD_httpContentTypeHeader",
               "storageFD_removeFileSqlTimeout",
               "storageFD_verifyAccessTokens",
               "storageFD_writeFileSqlTimeout",
               "storageModule_enableXbancCaching",
               "storageModule_maxUrlLength",
               "storageModule_returnFixedResponseCodeForAllCalls",
               "storageModule_urlPathRegEx",
               "storageModule_urlRedirectPath",
               "storageModule_urlReplacementString",
               "storageModule_urlStringToReplace",
               "stringsvr_flushStringsInterval",
               "stringsvr_loadStringsInterval",
               "stringsvr_reportingAggregateKeys",
               "sts_cert_subject",
               "sts_machine_token_expiration_seconds",
               "sts_partner_token_expiration_seconds",
               "sts_token_issuer_name",
               "sts_token_window_minutes",
               "sts_user_token_expiration_seconds",
               "tagrecycle_comber_job_batch_size",
               "tagrecycle_disassociated_job_batch_size",
               "tagrecycle_disassociater_high_value_files",
               "tagrecycle_disassociater_reservation_console_id",
               "tagrecycle_emailer_job_batch_size",
               "tagrecycle_emailer_job_file_path",
               "tagrecycle_emailer1_file_name",
               "tagrecycle_emailer2_file_name",
               "testfd_PermissionLevel",
               "tokenService_batchSize",
               "tokenService_considerStaleSeconds",
               "tokenService_delayBaseNumber",
               "tokenService_delayExponentFactor",
               "tokenService_finalOutputDirectory",
               "tokenService_keyType",
               "tokenService_keyVersion",
               "tokenService_maxFailureThreshold",
               "tokenService_maxNumTokens",
               "tokenService_scsBatchSize",
               "tokenService_sqlBatchSize",
               "tokenService_tempOutputDirectory",
               "tokenService_vetTokens",
               "ups_blacklistBlockIntervalSeconds",
               "ups_blacklistTimeoutThresholdCount",
               "ups_blacklistTimeoutTimespanSeconds",
               "user_forbiddenNamesReloadIntervalMinutes",
               "venturarr_aggregateRatingTimeoutSeconds",
               "venturarr_clientVersion",
               "venturarr_customerGroup",
               "venturarr_defaultConnectionLimit",
               "venturarr_deviceId",
               "venturarr_failFastEnabled",
               "venturarr_failFastMaxThreshold",
               "venturarr_failFastMinThreshold",
               "venturarr_failFastTimeWindow",
               "venturarr_formatSuperVuid",
               "venturarr_formatVuid",
               "venturarr_ignoreSslPolicyErrors",
               "venturarr_locale",
               "venturarr_padCredentialExpiryMilliseconds",
               "venturarr_serviceAuthKeyArray",
               "venturarr_serviceAuthKeyIndex",
               "venturarr_serviceDirectoryServiceUrl",
               "venturarr_singleRatingTimeoutSeconds",
               "venturarr_superUserVuidPart",
               "vortex_alwaysUseWorkerThread",
               "vortex_cake_stream_recipe_template_xml",
               "vortex_defaultEventTypeCountWindowSeconds",
               "vortex_defaultInputEventQueueSize",
               "vortex_logweb_v1_p3p",
               "vortex_logweb_v1_producer",
               "vortex_maxIoThreads",
               "vortex_maxWorkerThreadLatencyMs",
               "vortex_maxWorkerThreads",
               "vortex_maxWorkItemQueueSize",
               "vortex_minIoThreads",
               "vortex_minWorkerThreads",
               "vortex_numOverlappedIoOperations",
               "vortex_retrieveSgInfoForUnknownEvents",
               "vortex_udpReceiveBufferSize",
               "vortex_unknownEventHeaderVersion",
               "wcstats_AboveMax",
               "wcstats_BelowMax",
               "wcstats_EnumEntriesMax",
               "wcstats_EnumRawEntriesMax",
               "wcstats_EnumRawStartMin",
               "wcstats_EnumStartMax",
               "wcstats_EnumStartMin",
               "wcstats_LeaderboardListValidSeconds",
               "wcstats_RemoveDups",
               "wcstats_SingleAppDomain",
               "wcstats_SortByRating",
               "wcstats_TagListMax",
               "wctoolsmgmt_actionTableXML",
               "wctoolsmgmt_autopropLBServer",
               "wctoolsmgmt_autopropMMServer",
               "wctoolsmgmt_concurrentJobs",
               "wctoolsmgmt_pingInterval",
               "wctoolsmgmt_uploadPathRoot",
               "wctoolsmgmt_workPathRoot",
               "webSG_capturePath",
               "wmis_allowUrlOverride",
               "wmis_apiMaxRetryAttempts",
               "wmis_clientCertSubject",
               "wmis_dmpPurchaseGlobalVideoCampaignID",
               "wmis_dmpPurchaseGlobalVideoSKU",
               "wmis_dmpPurchaseVideoCategory",
               "wmis_failFastBlockIntervalSeconds",
               "wmis_failFastThresholdCount",
               "wmis_failFastThresholdIntervalSeconds",
               "wmis_getVideoPurchaseDetailsTimeoutSeconds",
               "wmis_serviceUrl",
               "xarb_AllowAlternateDestination",
               "xarb_BundleRetryPeriodInSeconds",
               "xarb_EnableDebugResult",
               "xarb_GarbageCollectionIntervalInSeconds",
               "xarb_InterfaceBucketInterceptThrottleInMillis",
               "xarb_MaxBundleRetrySeconds",
               "xarb_MaxDelayedTrustUpdates",
               "xarb_MaxSessionSeconds",
               "xarb_MaxStatsBundleSize",
               "xarb_MaxTournamentBundleSize",
               "xarb_MemoryUsageHighWaterMark",
               "xarb_MemoryUsageLowWaterMark",
               "xarb_MigrationWaitWindowMinutes",
               "xarb_SessionTimeoutExtensionSeconds",
               "xarb_TitleParameterReloadPeriodInSeconds",
               "xarb_TrailingReportRetriesWaitSeconds",
               "xarb_TrustFlushPeriodInSeconds",
               "xarb_TrustIdleSecondsBeforeFlush",
               "xarb_TrustSummationExecutionTimeInSeconds",
               "xarb_TrustSummationPeriodInSeconds",
               "xarb_TrustSummationRetryInSeconds",
               "xarb_TrustSummationTimeoutSeconds",
               "xarb_VerboseLogging",
               "xbanc_context_duration_alert_limit",
               "xbanc_fastFailBlockIntervalSeconds",
               "xbanc_fastFailTimeoutThresholdCount",
               "xbanc_fastFailTimeoutTimespanSeconds",
               "xbanc_heartbeat_interval",
               "xbanc_localCacheItemDuration",
               "xbanc_localCacheMaxSize",
               "xbanc_low_water_data_storage_bytes",
               "xbanc_max_key_length",
               "xbanc_record_maintenance_period",
               "xbanc_replyTimeout",
               "xbanc_total_data_storage_bytes",
               "xbos_allowMultiItemSubmitOrderTransactions",
               "xbos_auditEnabled",
               "xbos_AutoCacheFlushHour",
               "xbos_blockPurchaseMediaOffersSubmitOrderTransactions",
               "xbos_CTPPurchaseTransactionConsiderFailedSeconds",
               "xbos_ctpTimeConversionRatio",
               "xbos_CTPTransactionExpiredSeconds",
               "xbos_EnablePaymentTypeIdSupportInZuneCatalog",
               "xbos_gfwlOrderAttributeGuid",
               "xbos_limitedChildContentPurchaseCountryList",
               "xbos_limitedChildOfferTypePurchaseCountryList",
               "xbos_MaxCacheSize_ContentEnumerate",
               "xbos_MaxCacheSize_EnumerateTitlesByFilter",
               "xbos_MaxCacheSize_GetTitleDetails",
               "xbos_newContentWindowHours",
               "xbos_populateNewPurchaseHistoryFromOldPurchase",
               "xbos_pumpCTPPurchaseQueue",
               "xbos_pumpOffsetOrderQueue",
               "xbos_pumpSubmitOrderQueue",
               "xbos_queuePumpIntervalSeconds",
               "xbos_submitOrderTransactionConsiderFailedSeconds",
               "xbos_submitOrderTransactionExpiredSeconds",
               "xbos_subscriptionMaxTimeCredit",
               "xbos_titleActivation_disableAllTitles",
               "xbos_useExternalVideoMarketplaceCatalog",
               "xbos_xbox360OrderAttributeGuid",
               "xcache_connection_receive_timeout_milliseconds",
               "xcache_connection_send_timeout_milliseconds",
               "xcache_db_batchSize",
               "xcache_db_pollingInterval",
               "xcache_db_transactionTimeout",
               "xcache_db_usedatabaselocks",
               "XCache_MaxMessageBytes",
               "XCache_SocketBufferSize",
               "xcbk_auditEnabled",
               "xcbk_sslCertSubject",
               "XConnSrv_BulkGetBatchMaxSize",
               "XConnSrv_MaxMessageBytes",
               "XConnSrv_MaxObjectsPerMessage",
               "XConnSrv_MaxSubscriptionsPerConnection",
               "XConnSrv_SocketBufferSize",
               "XConnSrv_UseSGAuth",
               "xcrypto_DoRealPakTest",
               "xds_ARPRetryEventThrottle",
               "xds_ARPRetryIntervalInSeconds",
               "xds_gatewayLookupIntervalInSeconds",
               "xds_ICMPReplyAddr",
               "xds_infactionLimitPerMinute",
               "xds_maxLogLength",
               "xds_minICMPRequestLength",
               "xds_minLogRequestLength",
               "xds_skewTimeInMilliSecs",
               "xds_TOS",
               "xds_TTL",
               "xmatchfd_defaultSessionExpiration",
               "xmatchfd_disableAffiliateQuery",
               "xmatchfd_enableAuthCheck",
               "xmatchfd_enableTitlePerfCounters",
               "xmatchfd_fastFailBlockIntervalSeconds",
               "xmatchfd_fastFailBucketIntervalSeconds",
               "xmatchfd_fastFailReservedThreadsPerDB",
               "xmatchfd_fastFailTimeoutThresholdCount",
               "xmatchfd_fastFailTimeoutTimespanSeconds",
               "xmatchfd_fastFailTotalSharedThreads",
               "xmatchfd_insertRetries",
               "xmatchfd_nolockRetries",
               "xmatchfd_relaxXenonValidation",
               "xmatchfd_sessioncacheexpiration",
               "xmatchfd_valueOfAvoidingMe",
               "xmatchfd_valueOfCompletedGame",
               "xmatchfd_valueOfFriend",
               "xmatchfd_valueOfNegativeFeedback",
               "xmatchfd_valueOfPositiveFeedback",
               "xmgmt_ntevents",
               "xmstv_accessInfoUri",
               "xmstv_crldp",
               "xmstv_issuerCertName",
               "xmstv_lastCaRevocationTicks",
               "xmstv_maximumCertificatesAllowed",
               "xmstv_subjectNameSuffix",
               "xrlscan_allowHead",
               "xsts_issuer_name",
               "xsts_signing_cert_name",
               "xsuppapi_extraLicensesIncrementBy",
               "xsuppapi_extraLicensesMaximum",
               "xsuppapi_FNCFormatString",
               "xsuppapi_FNCRegenMaxTries",
               "xsuppapi_Xbox1AccountFNCFlags",
               "xsuppapi_XboxComAccountFNCFlags",
               "xsuppapi_XenonAccountGoldFNCFlags",
               "xsuppapi_XenonAccountSilverFNCFlags",
               "xsuppapi_ZuneAccountFNCFlags",
               "xtou_cacheDurationSeconds",
               "xuacs_auditEnabled",
               "xuacs_defaultGamercardReputation",
               "xuacs_familyGoldAssignmentCoolDownWaitIntervalDays",
               "xuacs_familyGoldAssignmentDistinctUsers",
               "xuacs_familyGoldAssignmentThrottlingWindowDays",
               "xuacs_familyGoldChangeWaitIntervalHours",
               "xuacs_FamilyGoldConvertionRatio",
               "xuacs_gamertagChangeWaitIntervalHours",
               "xuacs_generateGamertagMinsToReserve",
               "xuacs_graduateUserPumpQueue",
               "xuacs_graduateUserQueuePumpIntervalSeconds",
               "xuacs_graduateUserQueuePumpRetryLimit",
               "xuacs_hijackingIntervalHours",
               "xuacs_machineGamertagIntervalDays",
               "xuacs_machineGamertagThreshold",
               "xuacs_machinePassportIntervalDays",
               "xuacs_machinePassportThreshold",
               "xuacs_machineRecoveryIntervalDays",
               "xuacs_machineRecoveryThreshold",
               "xuacs_passport_generateddomain",
               "xuacs_passport_generatedprefix",
               "xuacs_passportChangeWaitIntervalHours",
               "xuacs_PassportCreateGeneratedRetries",
               "xuacs_replaceUserPassportDaysBetween",
               "xuacs_replaceUserPassportPumpQueue",
               "xuacs_replaceUserPassportQueuePumpIntervalSeconds",
               "xuacs_replaceUserPassportQueuePumpRetryLimit",
               "xuacs_seedbasedGamertagDefault",
               "xuacs_setNoAgeOutQueueIntervalSeconds",
               "xuacs_setNoAgeOutQueueRetryLimit",
               "xuacs_setNoAgeOutQueueStart",
               "xuacs_subscriptionNotificationWindowDays",
               "xuacs_subscriptionTenureGracePeriodDays",
               "xuacs_switchUserCountryConsiderExpiredSeconds",
               "xuacs_switchUserCountryDaysBetween",
               "xuacs_switchUserCountryMigrateAccountOfferId",
               "xuacs_switchUserCountryPumpQueue",
               "xuacs_switchUserCountryQueuePumpIntervalSeconds",
               "xuacs_switchUserCountryRetryTimeoutsImmediately",
               "xuacs_switchUserPassportDaysBetween",
               "xuacs_switchUserPassportPumpQueue",
               "xuacs_switchUserPassportQueuePumpIntervalSeconds",
               "xuacs_switchUserPassportQueuePumpRetryLimit",
               "xuacs_trialSubscriptionNotificationWindowDays",
               "xuacs_userDateWindowForThrottling",
               "xuacs_userGamertagIntervalDays",
               "xuacs_userGamertagThreshold",
               "xuacs_userNumberOfAccountsPerMachineId",
               "xuacs_userPassportIntervalDays",
               "xuacs_userPassportThreshold",
               "xuacs_userRecoveryIntervalDays",
               "xuacs_userRecoveryThreshold",
               "xuacs_WelcomeToXboxLiveMessageForGeneratedAccount",
        };

        // All the remaining, non-dynamic (static), settings.

        public static string[] StaticSettings = new string[]
        {
  
               "aamodule_audienceUriMode",
               "aamodule_certificateRevocationMode",
               "aamodule_certificateValidationMode",
               "aamodule_suppress_xmgmt_connection",
               "abch_abserviceUrl",
               "abch_allowQueryAtLoginAsQueryAtSignup",
               "abch_applicationId",
               "abch_getMessengerBuddiesTimeoutSeconds",
               "abch_getSoapConnectionPoolSize",
               "abch_sharingServiceUrl",
               "acceleration_allocation_page_size",
               "acceleration_allocation_sizes",
               "acceleration_max_key_length",
               "acceleration_notificationChangelistSize",
               "acceleration_numHashtableBuckets",
               "billing_proxy",
               "cleanser_fdbQueueMaxFreeEntriesCount",
               "cleanser_fdbUpdateIntervalSec",
               "cleanser_log_target",
               "cleanser_maxQueueLength",
               "cleanser_maxTcpConnections",
               "cleanser_workerThreadsPerProcessor",
               "config_cacheRefreshInterval",
               "config_loadTitleConnectionTimeoutSeconds",
               "config_minEventInterval",
               "crypto_serviceKeyType",
               "crypto_serviceKeyVersion",
               "download_contentDirectory",
               "eventsink_excludeApps",
               "feapp_completionPortThreads",
               "feapp_workerThreads",
               "global_buildVersion",
               "global_enableTestApis",
               "kdcsvc_askdc_checkForDos",
               "kdcsvc_askdc_DoS_numEntries",
               "kdcsvc_askdc_DoS2_cacheSize",
               "kdcsvc_xkdc_cacheTableSize",
               "kdcsvc_xkdc_DoS_checkForDos",
               "kdcsvc_xkdc_DoS_numEntries",
               "kdcsvc_xkdc_DoS2_cacheSize",
               "kdcsvc_xkdc_hashTableSize",
               "kdcsvc_xmacs_disableDOS",
               "kdcsvc_xmacs_DoS2_cacheSize",
               "kdcsvc_xmacs_nCipherInitTimeoutInSecs",
               "kdcsvc_xmacs_useNCipher",
               "kdcsvc_xmacs_UseTestMasterSigningKey",
               "kdcsvc_xmacs_UseTestXmacsKey",
               "lbsvr_BufferManagerPageSize",
               "lbsvr_DatabaseWriteThreads",
               "lbsvr_DbLoadingThreadCount",
               "lbsvr_DbLoadIntervalSeconds",
               "lbsvr_DbLoadRetryCount",
               "lbsvr_FullNamePagingFile",
               "lbsvr_IOThreadCount",
               "lbsvr_JobResetHour",
               "lbsvr_MaxCSndBuffer",
               "lbsvr_NetHelloTimeout",
               "lbsvr_NetMaxConnections",
               "lbsvr_PagingFileInitialSize",
               "lbsvr_PersisterRetryInterval",
               "lbsvr_ReservedPhysicalMemory",
               "lbsvr_SizeRcvBuffer",
               "lbsvr_SizeSndBuffer",
               "lbsvr_VirtualAllocSize",
               "leet_webcommunity_db_Enabled",
               "livecache_defaultConnectionLimit",
               "livepxy_forwardHeaders",
               "livepxy_MasterKeyVersion",
               "livepxy_maxGamerTagLookupsPerRequest",
               "livepxy_maxPUIDLookupsPerRequest",
               "livepxy_SiteKeyType",
               "livetitle_allowBaseVersionZero",
               "locale_AE",
               "locale_AT",
               "locale_AU",
               "locale_BE",
               "locale_BR",
               "locale_CA",
               "locale_CH",
               "locale_CL",
               "locale_CO",
               "locale_CZ",
               "locale_DE",
               "locale_DK",
               "locale_ES",
               "locale_FI",
               "locale_FR",
               "locale_GB",
               "locale_GR",
               "locale_HK",
               "locale_HU",
               "locale_IE",
               "locale_IT",
               "locale_JP",
               "locale_KR",
               "locale_language1",
               "locale_language10",
               "locale_language11",
               "locale_language12",
               "locale_language13",
               "locale_language14",
               "locale_language15",
               "locale_language16",
               "locale_language17",
               "locale_language18",
               "locale_language19",
               "locale_language2",
               "locale_language20",
               "locale_language3",
               "locale_language4",
               "locale_language5",
               "locale_language6",
               "locale_language7",
               "locale_language8",
               "locale_language9",
               "locale_MX",
               "locale_NL",
               "locale_NO",
               "locale_NZ",
               "locale_PL",
               "locale_PT",
               "locale_RU",
               "locale_SE",
               "locale_SG",
               "locale_TW",
               "locale_US",
               "locale_validLocales",
               "locale_ZA",
               "offer_cacheTimeSeconds",
               "partnermgr_webCaches",
               "passport_clientCertName",
               "passport_fakeService",
               "passport_partnerUrl",
               "passport_publicKeyCertUrl",
               "passport_siteAddress",
               "passport_siteAddressMsn",
               "passport_siteId",
               "passport_sitePolicy",
               "passport_sitePolicyMsn",
               "presence_PeerPort",
               "presence_SGQValRecvPort",
               "presence_SGQValSendPort",
               "presenceFD_NumPoolThreads",
               "presenceWidget_friendsCacheExpirationSeconds",
               "puidmgr_blockSize",
               "puidmgr_bucketCount",
               "puidmgr_userPuidBucket",
               "querylib_trustUpdates",
               "ratings_contenttype_mapping",
               "ratings_max_allowable_reviewcount",
               "reporting_DeleteRoot",
               "reporting_DistributionDataFileGrowth",
               "reporting_DistributionDataFileSize",
               "reporting_DistributionDBName",
               "reporting_DistributionLogFileGrowth",
               "reporting_DistributionLogFileSize",
               "reporting_DistributionMaxHistoryRetention",
               "reporting_DistributionMaxRetention",
               "reporting_ReplicationShare",
               "reporting_RSUtilPath",
               "reporting_SSISUseReplica",
               "reporting_WMISCertSubject",
               "reporting_WMISDBDrop",
               "reporting_WMISDBUrl",
               "setup_approot",
               "setup_logroot",
               "setup_secureUNC",
               "setup_sqldbroot",
               "setup_sqlftroot",
               "setup_sqllogroot",
               "sg_BlockLimit",
               "sg_ClientHistoryLimit",
               "sg_ClientLimit",
               "sg_ClientPortLimit",
               "sg_ConnectionServerPortLimit",
               "sg_DhInfoCacheSize",
               "sg_DhLimitHysteresisInMs",
               "sg_DhLimitOpsPerSec",
               "sg_EnableConnectionServices",
               "sg_PacketPool",
               "sg_PacketPoolMax",
               "sg_ProcessorQuantum",
               "sg_ShareDatacenterNicWithWindows",
               "sg_ShareInternetNicWithWindows",
               "SocialCache_BytesPerPooledBuffer",
               "SocialCache_DataThreadpoolSize",
               "SocialCache_MaxClientSockets",
               "SocialCache_MemCacheDllName",
               "SocialCache_RelationshipsLookupTableBuckets",
               "SocialCache_TCPKeepAliveTimeout",
               "SocialCache_UserLookupTableBuckets",
               "storageWidget_fakeFrontDoorFailures",
               "storageWidget_fakeXCache",
               "storageWidget_fakeXSig",
               "svct_heartbeatTimeout",
               "TagRecycleCronJobs",
               "titlevault_root",
               "toolsmgmt_filePrefix",
               "toolsmgmt_fileshare",
               "toolsmgmt_pollingInterval",
               "toolsmgmt_SDClient",
               "toolsmgmt_SDPort",
               "udpadpt_numOfThreads",
               "ups_clientCertName",
               "ups_getProfileTimeoutSeconds",
               "ups_partnerId",
               "ups_updateProfileTimeoutSeconds",
               "ups_url",
               "user_nameReservationMinutes",
               "wcgeneral_titleListValidSeconds",
               "wcsignature_createSignatureURL",
               "wcsignature_maximumAdminIdLength",
               "wcsignature_maximumVerifySignaturesPerRequest",
               "wcsignature_signatureSite",
               "wcsignature_verifySignatureURL",
               "wcusers_alertsSite",
               "wcusers_cacheExpirationSeconds",
               "wcusers_uacsGetUserSettingsURL",
               "wcusers_uacsLinkUserURL",
               "wcusers_uacsSite",
               "webSG_certIssuerCN1",
               "webSG_certIssuerCN2",
               "webSG_certIssuerCN3",
               "webSG_certIssuerCN4",
               "webSG_maxInReqSize",
               "wiredata_postLimit",
               "wiredata_stringLimit",
               "wiretap_AuthDataReplyPort",
               "wiretap_AuthDataWaitTimeInSecs",
               "wiretap_DumpDirectory",
               "wiretap_MaxNumOfRetrys",
               "wiretap_MaxNumOfTaps",
               "wiretap_MaxSGAuthDataRetry",
               "wiretap_NumOfCarrierNodes",
               "wiretap_NumOfReceiverNodes",
               "wiretap_PacketBufferSize",
               "wiretap_SGSessionTimeoutInSecs",
               "wiretap_UnwantedIPs",
               "xarb_NumberFlushBundleThreads",
               "xarb_NumberFlushTrustRatingThreads",
               "xcache_connectionTimeoutSeconds",
               "xcache_gamertag_hash_buckets",
               "XCache_MaxClientSockets",
               "xcache_maxPipeConnections",
               "xcache_memory_page_size",
               "xcache_passport_hash_buckets",
               "xcache_test_num_users",
               "xcache_test_random_seed",
               "xcache_userid_hash_buckets",
               "xcbk_billingNotificationTimeout",
               "xcbk_scs_heartbeatTimeout",
               "XConnSrv_BytesPerPooledBuffer",
               "XConnSrv_DataThreadpoolSize",
               "XConnSrv_MaxClientSockets",
               "XConnSrv_MemCacheDllName",
               "XConnSrv_NumLookupTableBuckets",
               "XConnSrv_TCPKeepAliveTimeout",
               "xcrypto_useNCipher",
               "xcrypto_useTestKey",
               "xds_cacheHashTableSize",
               "xds_cacheSize",
               "xds_eventCacheThrottleLifeTimeInSeconds",
               "xds_numberOfProcessingThreads",
               "xds_packetBufferSize",
               "xds_port",
               "xevents_buffers",
               "xevents_threads",
               "xlfsmon_AdminFdURL",
               "xlfsmon_ClientCertificateName",
               "xlfsmon_ClientCertificateThumbprint",
               "xlfsmon_ClientFdURL",
               "xlfsmon_DownloaderPath",
               "xlfsmon_EnvironmentName",
               "xlfsmon_ProxyURL",
               "xlfsmon_SaveDirectory",
               "xlfsmon_SubscriptionId",
               "xlfsmon_UseRealSTS",
               "xmatchfd_fastFailNumBuckets",
               "xmatchfd_fastFailTimeTolerance",
               "xmgmt_area_aainfo",
               "xmgmt_area_aamodule",
               "xmgmt_area_AccelerationClient",
               "xmgmt_area_AccelerationDebug",
               "xmgmt_area_AccelerationProxy",
               "xmgmt_area_ASkdc",
               "xmgmt_area_atTrace",
               "xmgmt_area_audit",
               "xmgmt_area_authsglog",
               "xmgmt_area_authsgtrace",
               "xmgmt_area_bcfgtrace",
               "xmgmt_area_blackbox",
               "xmgmt_area_blstTrace",
               "xmgmt_area_catalog",
               "xmgmt_area_catalogwatcherlog",
               "xmgmt_area_cfgtrace",
               "xmgmt_area_checkready",
               "xmgmt_area_cleanclips",
               "xmgmt_area_cleansermissingdata",
               "xmgmt_area_cleansertrace",
               "xmgmt_area_computil",
               "xmgmt_area_contentutiltrace",
               "xmgmt_area_crontest",
               "xmgmt_area_crontrace",
               "xmgmt_area_cryptomgr",
               "xmgmt_area_cryptotools",
               "xmgmt_area_ctpTransactionServiceLog",
               "xmgmt_area_ctpTransactionServiceTrace",
               "xmgmt_area_ctxDebug",
               "xmgmt_area_deactivator",
               "xmgmt_area_Debug",
               "xmgmt_area_DefaultNtLog",
               "xmgmt_area_DefaultTrace",
               "xmgmt_area_dmplog",
               "xmgmt_area_dmptrace",
               "xmgmt_area_domTrace",
               "xmgmt_area_DOS",
               "xmgmt_area_ElimEntrants",
               "xmgmt_area_ElimEvents",
               "xmgmt_area_Elimination",
               "xmgmt_area_elimtest",
               "xmgmt_area_enfTrace",
               "xmgmt_area_enmrdfTrace",
               "xmgmt_area_espengine",
               "xmgmt_area_EventService",
               "xmgmt_area_feedbacklog",
               "xmgmt_area_FeedbackProxy",
               "xmgmt_area_feedbackTrace",
               "xmgmt_area_finbusLog",
               "xmgmt_area_finbusTrace",
               "xmgmt_area_FlokenMap",
               "xmgmt_area_fseLog",
               "xmgmt_area_fseTrace",
               "xmgmt_area_geoFenceLog",
               "xmgmt_area_geoFenceTrace",
               "xmgmt_area_GetPostalCode",
               "xmgmt_area_glcTrace",
               "xmgmt_area_graduateUserTrace",
               "xmgmt_area_gtqTrace",
               "xmgmt_area_Integration",
               "xmgmt_area_KdcBase",
               "xmgmt_area_KdcCore",
               "xmgmt_area_kdcmanaged",
               "xmgmt_area_LbsTrace",
               "xmgmt_area_lbsvrclient",
               "xmgmt_area_listsTrace",
               "xmgmt_area_livecachelog",
               "xmgmt_area_livecachetrace",
               "xmgmt_area_livepxy",
               "xmgmt_area_livepxylog",
               "xmgmt_area_log",
               "xmgmt_area_LogCleanser",
               "xmgmt_area_LogCode",
               "xmgmt_area_LogCodeWindows",
               "xmgmt_area_LogCollectorModuleLog",
               "xmgmt_area_logCollectorModuleTrace",
               "xmgmt_area_LogDvd",
               "xmgmt_area_LogTitle",
               "xmgmt_area_LogWindows",
               "xmgmt_area_lua",
               "xmgmt_area_marketplacecatalog",
               "xmgmt_area_matchdblog",
               "xmgmt_area_matchdbtrace",
               "xmgmt_area_matchprestrace",
               "xmgmt_area_MatchProxy",
               "xmgmt_area_matchtrace",
               "xmgmt_area_MessageProxy",
               "xmgmt_area_messagingfd",
               "xmgmt_area_messagingfdLog",
               "xmgmt_area_MessagingLog",
               "xmgmt_area_metro",
               "xmgmt_area_mllog",
               "xmgmt_area_mltrace",
               "xmgmt_area_msgmanager",
               "xmgmt_area_msnrraggregationlog",
               "xmgmt_area_msnrraggregationtrace",
               "xmgmt_area_msnrrLog",
               "xmgmt_area_msnrrTrace",
               "xmgmt_area_musicnetLog",
               "xmgmt_area_musicnetTrace",
               "xmgmt_area_nametrace",
               "xmgmt_area_NicMgr",
               "xmgmt_area_NotificationDebug",
               "xmgmt_area_NotificationLog",
               "xmgmt_area_nrTrace",
               "xmgmt_area_offer",
               "xmgmt_area_oledbw",
               "xmgmt_area_passportLog",
               "xmgmt_area_passportTrace",
               "xmgmt_area_pathTrace",
               "xmgmt_area_PingLog",
               "xmgmt_area_PipeDbg",
               "xmgmt_area_plugintest",
               "xmgmt_area_Policy",
               "xmgmt_area_PPALoader",
               "xmgmt_area_PresenceDebug",
               "xmgmt_area_PresenceFDDebug",
               "xmgmt_area_PresenceFDLog",
               "xmgmt_area_PresenceLog",
               "xmgmt_area_PresenceProxy",
               "xmgmt_area_PresenceRPDebug",
               "xmgmt_area_profilelog",
               "xmgmt_area_progresslog",
               "xmgmt_area_prov",
               "xmgmt_area_provdr",
               "xmgmt_area_provisioning",
               "xmgmt_area_pss",
               "xmgmt_area_puidmgr",
               "xmgmt_area_QFlag",
               "xmgmt_area_QueryTest",
               "xmgmt_area_ratingstrace",
               "xmgmt_area_rdfTrace",
               "xmgmt_area_readsitekeys",
               "xmgmt_area_replacePassportTrace",
               "xmgmt_area_ReportConnection",
               "xmgmt_area_Reporting",
               "xmgmt_area_Reporting_v2",
               "xmgmt_area_rfhTrace",
               "xmgmt_area_rmfTrace",
               "xmgmt_area_selog",
               "xmgmt_area_serialnumber",
               "xmgmt_area_ServHlpDebug",
               "xmgmt_area_SgClientStats",
               "xmgmt_area_sginfotrace",
               "xmgmt_area_SGProxy",
               "xmgmt_area_soaptrace",
               "xmgmt_area_SocialCacheAPI",
               "xmgmt_area_SocialCacheConnection",
               "xmgmt_area_SocialCacheLog",
               "xmgmt_area_spslog",
               "xmgmt_area_spsproxy",
               "xmgmt_area_spsproxyLog",
               "xmgmt_area_spsqueuetrace",
               "xmgmt_area_spstrace",
               "xmgmt_area_sqltrace",
               "xmgmt_area_statslog",
               "xmgmt_area_stfdTrace",
               "xmgmt_area_stlog",
               "xmgmt_area_storageHealthTrace",
               "xmgmt_area_StorageModuleLog",
               "xmgmt_area_storageModuleTrace",
               "xmgmt_area_storageUtilsTrace",
               "xmgmt_area_stringLog",
               "xmgmt_area_StringProxy",
               "xmgmt_area_stringSvrHealthTrace",
               "xmgmt_area_stringTrace",
               "xmgmt_area_sts",
               "xmgmt_area_ststrace",
               "xmgmt_area_subcodemgr",
               "xmgmt_area_switchPassportTrace",
               "xmgmt_area_synccastLog",
               "xmgmt_area_synccastTrace",
               "xmgmt_area_TagRecycleCronJobs",
               "xmgmt_area_TALKER",
               "xmgmt_area_TCPCnt",
               "xmgmt_area_TCPConnection",
               "xmgmt_area_TeamProxy",
               "xmgmt_area_TeamsLog",
               "xmgmt_area_Test",
               "xmgmt_area_testfd",
               "xmgmt_area_TestUtilities",
               "xmgmt_area_title",
               "xmgmt_area_tmrlog",
               "xmgmt_area_tokenTrace",
               "xmgmt_area_toolspslog",
               "xmgmt_area_ToolsSrv",
               "xmgmt_area_ToolsSrvLog",
               "xmgmt_area_trace",
               "xmgmt_area_UDPADAPT",
               "xmgmt_area_UDPADPTLog",
               "xmgmt_area_UDPMGR",
               "xmgmt_area_UNITTEST",
               "xmgmt_area_user2",
               "xmgmt_area_userbillinginfo",
               "xmgmt_area_Vlan",
               "xmgmt_area_VortexFlow",
               "xmgmt_area_VortexOutput",
               "xmgmt_area_VortexOutputUnknown",
               "xmgmt_area_VortexTrace",
               "xmgmt_area_voucher",
               "xmgmt_area_wcAlertsLog",
               "xmgmt_area_wcgenerallog",
               "xmgmt_area_wcgeneraltrace",
               "xmgmt_area_wcMessagingLog",
               "xmgmt_area_wcMessagingTrace",
               "xmgmt_area_wcmusiclog",
               "xmgmt_area_wcpresencelog",
               "xmgmt_area_wcQueryLog",
               "xmgmt_area_wcsignaturelog",
               "xmgmt_area_wcstatscache",
               "xmgmt_area_wcstatsdomain",
               "xmgmt_area_wcstatslog",
               "xmgmt_area_wcstatstrace",
               "xmgmt_area_wcstoragelog",
               "xmgmt_area_wcteamslog",
               "xmgmt_area_wctoolsmgmtlog",
               "xmgmt_area_wctoolsmgmttrace",
               "xmgmt_area_wcuserslog",
               "xmgmt_area_wcutilitieslog",
               "xmgmt_area_wcutilitiestrace",
               "xmgmt_area_websg",
               "xmgmt_area_WINHTTP",
               "xmgmt_area_WireDataBin",
               "xmgmt_area_WireDataTxt",
               "xmgmt_area_wmisLog",
               "xmgmt_area_wmisTrace",
               "xmgmt_area_wrfTrace",
               "xmgmt_area_wsttrace",
               "xmgmt_area_xarblog",
               "xmgmt_area_XBancClient",
               "xmgmt_area_XBancDebug",
               "xmgmt_area_XBancProxy",
               "xmgmt_area_xbos",
               "xmgmt_area_xboxcom",
               "xmgmt_area_XCacheClient",
               "xmgmt_area_XCacheData",
               "xmgmt_area_XCacheDatabase",
               "xmgmt_area_XCacheLog",
               "xmgmt_area_XCacheLookup",
               "xmgmt_area_XCacheProxy",
               "xmgmt_area_XCacheService",
               "xmgmt_area_xcbk",
               "xmgmt_area_XConnSrvAPI",
               "xmgmt_area_XConnSrvCache",
               "xmgmt_area_XConnSrvConnection",
               "xmgmt_area_XConnSrvLog",
               "xmgmt_area_XConnSrvSubscription",
               "xmgmt_area_XDb",
               "xmgmt_area_Xds",
               "xmgmt_area_Xkdc",
               "xmgmt_area_XkdcTicketLog",
               "xmgmt_area_xlastutil",
               "xmgmt_area_xlisttrace",
               "xmgmt_area_xmachine",
               "xmgmt_area_XMACS",
               "xmgmt_area_XMGMT",
               "xmgmt_area_XomInstrumentation",
               "xmgmt_area_xqry",
               "xmgmt_area_xrltrace",
               "xmgmt_area_xsig",
               "xmgmt_area_xsiglog",
               "xmgmt_area_xsuppapi",
               "xmgmt_area_xsuppapiEmailSentLog",
               "xmgmt_area_xsuppapiLog",
               "xmgmt_area_xuacs",
               "xmgmt_area_XWireTap",
               "xmgmt_area_XWireTapHash",
               "xmgmt_area_XWireTapNicMgr",
               "xmgmt_area_XWireTapProdCons",
               "xmgmt_default_target_settings",
               "xmgmt_target_",
               "xmgmt_target_catalogwatcherlog",
               "xmgmt_target_cleansermissingdata",
               "xmgmt_target_ctpTransactionServiceLog",
               "xmgmt_target_dmplog",
               "xmgmt_target_espengine",
               "xmgmt_target_geofencelog",
               "xmgmt_target_log",
               "xmgmt_target_logcleanser",
               "xmgmt_target_logcode",
               "xmgmt_target_logcodewindows",
               "xmgmt_target_logdvd",
               "xmgmt_target_logwindows",
               "xmgmt_target_lua",
               "xmgmt_target_msglog",
               "xmgmt_target_msnrraggregationlog",
               "xmgmt_target_musicnetlog",
               "xmgmt_target_notlog",
               "xmgmt_target_passportlog",
               "xmgmt_target_preslog",
               "xmgmt_target_remote",
               "xmgmt_target_report",
               "xmgmt_target_sgclientstats",
               "xmgmt_target_spslog",
               "xmgmt_target_synccastlog",
               "xmgmt_target_teamslog",
               "xmgmt_target_ticketlog",
               "xmgmt_target_wmislog",
               "xmgmt_target_xdslog",
               "xmgmt_target_XomInstrumentationLog",
               "xmgmt_target_xsuppapiemaillog",
               "xmgmt_target_xsuppapilog",
               "xmgmt_targets",
               "xrlutil_allowAlternateUrl",
               "xuacs_allowClearSubscriptions",
               "xuacs_allowDisableSubscription",
               "xuacs_allowGetNoAgeOut",
               "xuacs_allowSetUserAccountStatus",
               "xuacs_allowSetUserSettings2",
               "xuacs_allowUncheckedRecovery",
               "xuacs_autoGenCC",
               "xuacs_billingdecline_notificationcount",
               "xuacs_domain",
               "xuacs_link_failureWindowMinutes",
               "xuacs_link_maxFailedAttempts",
               "xuacs_max_family_dependents",
               "xuacs_restore_failureWindowMinutes",
               "xuacs_restore_maxFailedAttempts",
               "xuacs_switchUserCountryAllowMultipleSubscriptions",
               "xuacs_xonwatch_creditCard",
               "xuacs_xonwatch_ips",
               "xuacs_xonwatch_voucher",
        };



    }
    
    // MultiSettings
    [ComVisible(false)]
    public class MultiSetting 
    {
  
        public const string aamodule_antidosIpOverrides = "aamodule_antidosIpOverrides";
        public const string aamodule_audienceUris = "aamodule_audienceUris";
        public const string aamodule_rpsSiteNames = "aamodule_rpsSiteNames";
        public const string aamodule_serviceCertsSubject = "aamodule_serviceCertsSubject";
        public const string aamodule_trustedIssuersSubject = "aamodule_trustedIssuersSubject";
        public const string aamodule_XblEnhancedKeyUsages = "aamodule_XblEnhancedKeyUsages";
        public const string authsg_hostNameMappings = "authsg_hostNameMappings";
        public const string billing_geoid_region = "billing_geoid_region";
        public const string billing_nonUserBillingErrors = "billing_nonUserBillingErrors";
        public const string billingNotifications_ClientCertificate = "billingNotifications_ClientCertificate";
        public const string billingNotifications_CreditCardDeclineReason = "billingNotifications_CreditCardDeclineReason";
        public const string catalog_storeCatalogDefault = "catalog_storeCatalogDefault";
        public const string catalog_storeMediaTypeCatalogOverride = "catalog_storeMediaTypeCatalogOverride";
        public const string community_cacheDataTypes = "community_cacheDataTypes";
        public const string etx_manifest_producers = "etx_manifest_producers";
        public const string fastEspFlatFieldsDateTime = "fastEspFlatFieldsDateTime";
        public const string fastEspFlatFieldsInt32 = "fastEspFlatFieldsInt32";
        public const string fastEspFlatFieldsSingle = "fastEspFlatFieldsSingle";
        public const string fastEspFlatFieldsString = "fastEspFlatFieldsString";
        public const string fastEspFlatFieldsXml = "fastEspFlatFieldsXml";
        public const string fastEspMarketplaceIngestionIps = "fastEspMarketplaceIngestionIps";
        public const string fastEspNavigatorParameters = "fastEspNavigatorParameters";
        public const string fastEspOrderByParameters = "fastEspOrderByParameters";
        public const string fastEspRemappingParameters = "fastEspRemappingParameters";
        public const string fastEspReplaceDashForParameter = "fastEspReplaceDashForParameter";
        public const string fastEspSpellCheckLanguage = "fastEspSpellCheckLanguage";
        public const string fastRatingExemptGCForTitles = "fastRatingExemptGCForTitles";
        public const string fastRatingExemptMediaTypes = "fastRatingExemptMediaTypes";
        public const string fastRatingNonExemptMediaIds = "fastRatingNonExemptMediaIds";
        public const string fastRatingNonExemptRatingSystem = "fastRatingNonExemptRatingSystem";
        public const string feapp_compressionPaths = "feapp_compressionPaths";
        public const string geofencing_territoryMapping = "geofencing_territoryMapping";
        public const string kdcsvc_xkdc_legacyPcTitles = "kdcsvc_xkdc_legacyPcTitles";
        public const string kdcsvc_xkdc_sgSite1Ips = "kdcsvc_xkdc_sgSite1Ips";
        public const string liveinfo_allowed_shared_config_names = "liveinfo_allowed_shared_config_names";
        public const string mix_offerMgmt_nonOfferType = "mix_offerMgmt_nonOfferType";
        public const string passport_secretQuestionsXml = "passport_secretQuestionsXml";
        public const string pdlc_mediatypes = "pdlc_mediatypes";
        public const string presenceFD_StringPresence_BlackList = "presenceFD_StringPresence_BlackList";
        public const string ratings_mediatypes = "ratings_mediatypes";
        public const string reporting_nonSplitComponentIds = "reporting_nonSplitComponentIds";
        public const string reporting_ReportServerAllowedIPs = "reporting_ReportServerAllowedIPs";
        public const string scs_creditCardAuthApis = "scs_creditCardAuthApis";
        public const string sg_NullMachineId = "sg_NullMachineId";
        public const string storageModule_DefaultAvatarPicBody = "storageModule_DefaultAvatarPicBody";
        public const string storageModule_DefaultAvatarPicLarge = "storageModule_DefaultAvatarPicLarge";
        public const string storageModule_DefaultAvatarPicSmall = "storageModule_DefaultAvatarPicSmall";
        public const string storageModule_urlFilePathExclusionSet = "storageModule_urlFilePathExclusionSet";
        public const string storageModule_validResponseCodesForCacheUpdate = "storageModule_validResponseCodesForCacheUpdate";
        public const string stringsvr_LogStringPrefix = "stringsvr_LogStringPrefix";
        public const string sts_audienceDenyList = "sts_audienceDenyList";
        public const string testfd_API_PermissionLevel = "testfd_API_PermissionLevel";
        public const string user_forbiddenNamesExcludedTitles = "user_forbiddenNamesExcludedTitles";
        public const string vortex_cake_log_config_xml = "vortex_cake_log_config_xml";
        public const string vortex_cake_query_config_xml = "vortex_cake_query_config_xml";
        public const string vortex_categoriesAllowedThroughIFLC = "vortex_categoriesAllowedThroughIFLC";
        public const string xbos_ContentOfferIdsForReporting = "xbos_ContentOfferIdsForReporting";
        public const string xbos_freeGamertagOffers = "xbos_freeGamertagOffers";
        public const string xbos_limitedChildContentPurchaseAllowedMediaTypes = "xbos_limitedChildContentPurchaseAllowedMediaTypes";
        public const string xbos_limitedChildPurchaseAllowedOfferTypes = "xbos_limitedChildPurchaseAllowedOfferTypes";
        public const string xbos_reducedPriceCheckStores = "xbos_reducedPriceCheckStores";
        public const string xbos_subscriptionCountryCreditMapping = "xbos_subscriptionCountryCreditMapping";
        public const string xbos_titleActivation_testTitles = "xbos_titleActivation_testTitles";
        public const string xbos_zeroTaxIncludedCountryList = "xbos_zeroTaxIncludedCountryList";
        public const string xmgmt_eventThrottles = "xmgmt_eventThrottles";
        public const string xuacs_nameToClientTypeMapping = "xuacs_nameToClientTypeMapping";
        public const string xuacs_platformToClientTypeMapping = "xuacs_platformToClientTypeMapping";
  
        public static string[] Settings = new string[]
        {
  
               "aamodule_antidosIpOverrides",
               "aamodule_audienceUris",
               "aamodule_rpsSiteNames",
               "aamodule_serviceCertsSubject",
               "aamodule_trustedIssuersSubject",
               "aamodule_XblEnhancedKeyUsages",
               "authsg_hostNameMappings",
               "billing_geoid_region",
               "billing_nonUserBillingErrors",
               "billingNotifications_ClientCertificate",
               "billingNotifications_CreditCardDeclineReason",
               "catalog_storeCatalogDefault",
               "catalog_storeMediaTypeCatalogOverride",
               "community_cacheDataTypes",
               "etx_manifest_producers",
               "fastEspFlatFieldsDateTime",
               "fastEspFlatFieldsInt32",
               "fastEspFlatFieldsSingle",
               "fastEspFlatFieldsString",
               "fastEspFlatFieldsXml",
               "fastEspMarketplaceIngestionIps",
               "fastEspNavigatorParameters",
               "fastEspOrderByParameters",
               "fastEspRemappingParameters",
               "fastEspReplaceDashForParameter",
               "fastEspSpellCheckLanguage",
               "fastRatingExemptGCForTitles",
               "fastRatingExemptMediaTypes",
               "fastRatingNonExemptMediaIds",
               "fastRatingNonExemptRatingSystem",
               "feapp_compressionPaths",
               "geofencing_territoryMapping",
               "kdcsvc_xkdc_legacyPcTitles",
               "kdcsvc_xkdc_sgSite1Ips",
               "liveinfo_allowed_shared_config_names",
               "mix_offerMgmt_nonOfferType",
               "passport_secretQuestionsXml",
               "pdlc_mediatypes",
               "presenceFD_StringPresence_BlackList",
               "ratings_mediatypes",
               "reporting_nonSplitComponentIds",
               "reporting_ReportServerAllowedIPs",
               "scs_creditCardAuthApis",
               "sg_NullMachineId",
               "storageModule_DefaultAvatarPicBody",
               "storageModule_DefaultAvatarPicLarge",
               "storageModule_DefaultAvatarPicSmall",
               "storageModule_urlFilePathExclusionSet",
               "storageModule_validResponseCodesForCacheUpdate",
               "stringsvr_LogStringPrefix",
               "sts_audienceDenyList",
               "testfd_API_PermissionLevel",
               "user_forbiddenNamesExcludedTitles",
               "vortex_cake_log_config_xml",
               "vortex_cake_query_config_xml",
               "vortex_categoriesAllowedThroughIFLC",
               "xbos_ContentOfferIdsForReporting",
               "xbos_freeGamertagOffers",
               "xbos_limitedChildContentPurchaseAllowedMediaTypes",
               "xbos_limitedChildPurchaseAllowedOfferTypes",
               "xbos_reducedPriceCheckStores",
               "xbos_subscriptionCountryCreditMapping",
               "xbos_titleActivation_testTitles",
               "xbos_zeroTaxIncludedCountryList",
               "xmgmt_eventThrottles",
               "xuacs_nameToClientTypeMapping",
               "xuacs_platformToClientTypeMapping",
        };
    }
    
    // ConfigBlobs
    [ComVisible(false)]
    public class ConfigBlob
    {
  
        public const string etx_schema_document = "etx_schema_document";
  
        public static string[] Settings = new string[]
        {
  
               "etx_schema_document",
        };
    }
    

  
}
