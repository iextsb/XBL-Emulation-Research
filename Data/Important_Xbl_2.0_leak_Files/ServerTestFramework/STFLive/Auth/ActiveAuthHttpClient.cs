//Higher level client for talking to the ActiveAuth gateway.

using System;
using System.Net;
using System.Collections.Generic;
using System.Text;
using System.Data.SqlClient;

using ServerTestFramework;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary>
    /// Exceptions thrown by the ActiveAuthClient itself.
    /// </summary>
    public class ActiveAuthException: Exception
    {
        public ActiveAuthException(string message): base(message) {}
    }

    /// <summary>
    /// For handling configuration/settings for activeauth.
    /// Requires Npdb access.
    /// </summary>
    public class ActiveAuthHttpConfig
    {
        public static string GetServerName()
        {
            SetupEnv();
            return cachedServerName;
        }
        public static ushort GetServerPort()
        {
            SetupEnv();
            return cachedServerPort;
        }

        //Override the server to run against with a custom one
        public static void OverrideServer(string ip, ushort port)
        {
            cachedServerName=ip;
            cachedServerPort=port;
            cachedNamePortEnvironment=Global.XEnv.GetEnv();
            targetOverriden=true;
        }

        //Restore server to use to the default
        public static void ResetServer()
        {
            cachedServerName=null;
            cachedServerPort=0;
            cachedNamePortEnvironment=null;
            targetOverriden=false;
        }

        /// <summary>
        /// Represents an entry in npdb's t_activeauth_policies.
        /// </summary>
        public class PolicyEntry
        {
            public string Path="/test/default";     //path the policy applies to (example: /foo)
            public bool AuthRequired=false;         //whether authorization (can only be true if AuthPolicy is not null)
            public string AuthPolicy=null;          //name of the passport ticket policy
            public bool SSLRequired=false;          //if an ssl connection is required
            public bool AntiDOS=false;              //if DOS protection is enabled
            /// <summary>If true, the passport user must map to a valid XUID (requires AuthRequired to be true).</summary>
            public bool RequiresXuid = false;
            /// <summary>If true, throttling is enabled.</summary>
            public bool Throttle = false;
            /// <summary>Throttle halflife in seconds.</summary>
            public int ThrottleHalflifeSeconds = 0;
            /// <summary>Throttle threshold.</summary>
            public int ThrottleThreshold = 0;
            public string Environment = "ALL";
            public string AuthHeader = null;
            public bool RequiresClientCert = false;
            public bool RequiresMachineId = false;
            public string AllowedAuthMethods = null;
            public string Instance = "activeauth";
            public string AllowListHeadersIncoming = null;
            public string AllowListHeadersOutgoing = null;
            public int RegexOrder = 0;

            //
            public PolicyEntry()
            {}
            public PolicyEntry(string p, bool ar, string ap, bool ssl, bool dos)
            {
                Path=p;
                AuthRequired=ar;
                AuthPolicy=ap;
                SSLRequired=ssl;
                AntiDOS=dos;
            }

            public PolicyEntry (string p, bool ar, string ap, bool ssl, bool dos, bool xuid, bool throttle, int halflife, int threshold)
            {
                Path = p;
                AuthRequired = ar;
                AuthPolicy = ap;
                SSLRequired = ssl;
                AntiDOS = dos;
                RequiresXuid = xuid;
                Throttle = throttle;
                ThrottleHalflifeSeconds = halflife;
                ThrottleThreshold = threshold;
            }
        }

        /// <summary>
        /// Updates or adds a policy entry to npdb for the module (t_activeauth_policies)
        /// </summary>
        public static void SetPolicyEntry (string p, bool ar, string ap, bool ssl, bool dos, bool xuid, bool throttle, int halflife, int threshold)
        {
            SetPolicyEntry(new PolicyEntry(p, ar, ap, ssl, dos, xuid, throttle, halflife, threshold));
        }

        /// <summary>
        /// Updates or adds a policy entry to npdb for the module (t_activeauth_policies)
        /// </summary>
        public static PolicyEntry SetPolicyEntry(PolicyEntry entry)
        {
            PolicyEntry oldEntry = GetPolicyEntry(entry.Path, entry.Environment, entry.Instance);
            Npdb npdb=new Npdb();
            npdb.ConnectToServer();
            npdb.IssueCommand(SetPolicyEntry_SQL(entry));
            npdb.Close();

            //verify
            //if (GetPolicyEntry(entry.Path)==null) throw new Exception("t_activeauth_policies did not seem to have the newly added row");

            //Global.RO.Info("Set ActiveAuth policy: "+entry.Path+"  auth="+(entry.AuthRequired?"yes":"no")+" policy="+(entry.AuthPolicy==null?"none":entry.AuthPolicy)+" ssl="+(entry.SSLRequired?"yes":"no")+" dos="+(entry.AntiDOS?"yes":"no"));
            return oldEntry;
        }

        /// <summary>
        /// Creates the SQL for updating/adding the policy entry.
        /// </summary>
        public static string SetPolicyEntry_SQL (PolicyEntry entry)
        {
            if (string.IsNullOrEmpty(entry.Path))
            {
                throw new Exception("Path must be at least 1 character");
            }

            if (string.IsNullOrEmpty(entry.Environment))
            {
                throw new Exception("Environment must be at least 1 character");
            }

            if (entry.Instance == null)
            {
                throw new Exception("Instance must not be null.");
            }

            return String.Format(@"
if exists (select null from t_activeauth_policies where vc_policy_key = '{0}' and vc_environment = '{9}' and
           vc_instance like '%{14}%') begin
    update t_activeauth_policies set
        b_requires_authentication = {1}, vc_auth_policy = {2}, b_ssl = {3}, b_antidos = {4},
        b_requires_xuid = {5}, b_throttle = {6}, i_throttle_halflife_seconds = {7}, i_throttle_threshold = {8},
        vc_auth_header = {10}, b_requires_clientcert = {11}, b_requires_machineid = {12},
        vc_allowed_auth_methods = {13}, vc_allowlistheadersincoming = {15}, vc_allowlistheadersoutgoing = {16}
        where vc_policy_key = '{0}' and vc_environment = '{9}' and vc_instance like '%{14}%'
end else begin
    insert into t_activeauth_policies
        (vc_policy_key , b_requires_authentication  , vc_auth_policy      , b_ssl         , 
         b_antidos     , b_requires_xuid            ,
         b_throttle    , i_throttle_halflife_seconds, i_throttle_threshold, vc_environment, 
         vc_auth_header, b_requires_clientcert      , b_requires_machineid, vc_allowed_auth_methods,
         vc_instance   , vc_allowlistheadersincoming, vc_allowlistheadersoutgoing, i_regex_order) values
        ('{0}'         , {1}                        , {2}                 , {3}           ,
         {4}           , {5}                        ,
         {6}           , {7}                        , {8}                 , '{9}'         ,
         {10}          , {11}                       , {12}                , {13}          ,
         '{14}'        , {15}                       , {16}                , {17})
end
",              // {0}                       , {1}
                entry.Path.Replace("'", "''"), (entry.AuthRequired ? 1 : 0), 
                // {2}
                (entry.AuthPolicy == null ? "null" : "'" + entry.AuthPolicy.Replace("'", "''") + "'"),
                // {3}                     , {4}
                (entry.SSLRequired ? 1 : 0), (entry.AntiDOS ? 1 : 0),
                // {5}                      , {6}
                (entry.RequiresXuid ? 1 : 0), (entry.Throttle ? 1 : 0),
                // {7}
                (entry.Throttle ? entry.ThrottleHalflifeSeconds.ToString() : "null"),
                // {8}
                (entry.Throttle ? entry.ThrottleThreshold.ToString() : "null"),
                // {9}
                entry.Environment.Replace("'", "''"),
                // {10}
                (entry.AuthHeader == null ? "null" : "'" + entry.AuthHeader.Replace("'", "''") + "'"),
                // {11}                           , {12}
                (entry.RequiresClientCert ? 1 : 0), (entry.RequiresMachineId ? 1 : 0),
                // {13}
                (entry.AllowedAuthMethods == null ? "null" : "'" + entry.AllowedAuthMethods.Replace("'", "''") + "'"),
                // {14}
                entry.Instance.Replace("'", "''"),
                // {15}
                (entry.AllowListHeadersIncoming == null ? "null" : "'" + entry.AllowListHeadersIncoming.Replace("'", "''") + "'"),
                // {16}
                (entry.AllowListHeadersOutgoing == null ? "null" : "'" + entry.AllowListHeadersOutgoing.Replace("'", "''") + "'"),
                // {17}
                entry.RegexOrder.ToString()
                );
        }

        /// <summary>
        /// Retrieves a policy entry from npdb, given the path that it applies to
        /// </summary>
        public static PolicyEntry GetPolicyEntry (string path)
        {
            return GetPolicyEntry(path, null, null);
        }

        /// <summary>
        /// Retrieves a policy entry from npdb, given the path that it applies to
        /// </summary>
        public static PolicyEntry GetPolicyEntry (string path, string environment)
        {
            return GetPolicyEntry(path, environment, null);
        }

        /// <summary>
        /// Retrieves a policy entry from npdb, given the path that it applies to
        /// </summary>
        public static PolicyEntry GetPolicyEntry (string path, string environment, string instance)
        {
            if (path.Length<1) throw new Exception("Path must be at least 1 char");
            string query =
@"select b_requires_authentication, vc_auth_policy, b_ssl, b_antidos,
    b_requires_xuid, b_throttle, i_throttle_halflife_seconds, i_throttle_threshold,
    vc_environment, vc_auth_header, b_requires_clientcert, b_requires_machineid,
    vc_allowed_auth_methods, vc_instance, vc_allowlistheadersincoming,
    vc_allowlistheadersoutgoing
    from t_activeauth_policies where vc_policy_key = '" + path.Replace("'", "''") + "'";
            if (environment != null)
            {
                query += " and vc_environment = '" + environment.Replace("'", "''") + "'";
            }
            if (instance != null)
            {
                query += " and vc_instance like '%" + instance.Replace("'", "''") + "%'";
            }

            //do query
            Npdb npdb=new Npdb();
            npdb.ConnectToServer();
            SqlDataReader reader;
            npdb.ReadData(query, out reader);
            if (!reader.Read()) return null;

            //grab data from it
            PolicyEntry entry=new PolicyEntry();
            entry.Path=path;
            entry.AuthRequired = reader.GetBoolean(0);
            try
            {
                entry.AuthPolicy = reader.GetString(1);
            }
            catch {} //don't feel like fighting C# today.. default to null
            entry.SSLRequired = reader.GetBoolean(2);
            entry.AntiDOS = reader.GetBoolean(3);

            entry.RequiresXuid = reader.GetBoolean(4);
            entry.Throttle = reader.GetBoolean(5);
            if (!reader.IsDBNull(6)) { entry.ThrottleHalflifeSeconds = reader.GetInt32(6); }
            if (!reader.IsDBNull(7)) { entry.ThrottleThreshold = reader.GetInt32(7); }

            entry.Environment = reader.GetString(8);
            entry.AuthHeader = (reader.IsDBNull(9) ? null : reader.GetString(9));
            entry.RequiresClientCert = reader.GetBoolean(10);
            entry.RequiresMachineId = reader.GetBoolean(11);

            entry.AllowedAuthMethods = reader.IsDBNull(12) ? null : reader.GetString(12);
            entry.Instance = reader.IsDBNull(13) ? null : reader.GetString(13);
            entry.AllowListHeadersIncoming = reader.IsDBNull(14) ? null : reader.GetString(14);
            entry.AllowListHeadersOutgoing = reader.IsDBNull(15) ? null : reader.GetString(15);

            if (reader.Read())
            {
                if (instance == String.Empty)
                    Global.RO.Warn("Environment and/or instance was not specified, and there are multiple entries for the policy key (" + path + "). Getting just one.");
                else
                    throw new ArgumentException("Environment and/or instance was not specified, and there are multiple entries for the policy key (" + 
                    path + ").");
            }

            //
            reader.Close();
            npdb.Close();
            return entry;
        }

        /// <summary>
        /// Removes a policy entry from npdb.
        /// </summary>
        public static bool RemovePolicyEntry (string path)
        {
            return RemovePolicyEntry(path, null, null);
        }

        /// <summary>
        /// Removes a policy entry from npdb.
        /// </summary>
        public static bool RemovePolicyEntry (string path, string environment)
        {
            return RemovePolicyEntry(path, environment, null);
        }

        /// <summary>
        /// Removes a policy entry from npdb.
        /// </summary>
        public static bool RemovePolicyEntry(string path, string environment, string instance)
        {
            if (path.Length<1) throw new Exception("Path must be at least 1 char");

            //do query
            string query = "delete from t_activeauth_policies where vc_policy_key='" + path.Replace("'", "''") + "'";
            if (environment != null)
            {
                query += " and vc_environment = '" + environment.Replace("'", "''") + "'";
            }
            if (instance != null)
            {
                query += " and vc_instance like '%" + instance.Replace("'", "''") + "%'";
            }

            Npdb npdb=new Npdb();
            npdb.ConnectToServer();
            int rows=npdb.IssueCommand(query);
            npdb.Close();

            return rows==1;
        }

        /// <summary>
        /// Does an xmgmtc reload command on aamodule (to cause the policies to be reloaded)
        /// </summary>
        public static void AAModuleReload()
        {
            Global.RO.Info("Reloading aamodule (authsg).  This will fail(ok) if no appdomains are currently running...");
            Global.XEnv.ExecuteXmgmtCommand("authsg", "e :aamodule reload");
        }

        //
        private static string cachedServerName;
        private static ushort cachedServerPort;
        private static string cachedNamePortEnvironment=null;
        private static object cachedNamePortLock=new object();
        private static bool targetOverriden=false;

        private static void SetupEnv()
        {
            if (targetOverriden) return;

            if (cachedNamePortEnvironment==null || cachedNamePortEnvironment!=Global.XEnv.GetEnv())
            {
                lock (cachedNamePortLock)
                {
                    if (cachedNamePortEnvironment==null || cachedNamePortEnvironment!=Global.XEnv.GetEnv())
                    {
                        cachedNamePortEnvironment=Global.XEnv.GetEnv();

                        IPEndPoint eps=Global.XEnv.GetVirtualInterface("authsg");
                        //if (eps.Length!=1) throw new Exception("There is not exactly 1 interface for 'aaifdreflector', but there are "+eps.Length+".  Don't know which to use.");
                        IPEndPoint ep=eps;//[0];
                        cachedServerName=ep.Address.ToString();
                        cachedServerPort=(ushort)ep.Port;

                        Global.RO.Debug("Using authsg: "+cachedServerName+" port "+cachedServerPort);
                    }
                }
            }
        }
    };

    /// <summary>
    /// For making actual requests through the activeauth gateway.
    /// Can run from anywhere that has idcrl set up corectly.
    /// </summary>
    public class ActiveAuthHttpClient
    {
        #region ctor

        //static ctor
        static ActiveAuthHttpClient()
        {
            //init passport idcrl
            AuthClientBase.InitializePassportIDCRL();
        }

        //ctor
        public ActiveAuthHttpClient(): this(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort())
        {
        }
        public ActiveAuthHttpClient(string server, ushort port)
        {
            this.port=port;
            this.server=server;

            http=new HttpClient(server,port);
        }

        #endregion //ctor

        #region Public Fields

        //what we are connected to
        public string Server
        { get {return server;} }
        public ushort Port
        { get {return port;} }

        //user passport credentials
        public string PassportName="";
        public string PassportPassword="";
        public string PassportTicket="";    //filled in automatically

        #endregion //Public Fields

        #region Public Static Helpers

        /// <summary>
        /// Validates that there are no unacceptable duplicate headers.
        /// </summary>
        public static void CheckMinimalResponseHeaders(HttpClient.Response res)
        {
            if (res==null)
            {
                throw new ActiveAuthException("No response to check.");
            }

            //not the most effecient, but gets it done for now
            foreach (KeyValuePair<string,string> pair in res.Headers)
            {
                //check for duplicates of headers
                string []vals=res.GetHeaders(pair.Key);

                if (vals.Length>1)
                {
                    //only these are allowed duplicates
                    if (pair.Key=="WWW-Authenticate")
                    {}
                    else
                    {
                        throw new ActiveAuthException("Duplicate header found in response: "+pair.Key);
                    }
                }
            }
        }

        /// <summary>
        /// Validates that a WWW-Authenticate: WLID1.0 header contains valid fields.
        /// Returns the parsed WLID fields.
        /// </summary>
        public static Dictionary<string,string> CheckWLIDHeader(HttpClient.Response res)
        {
            Dictionary<string,string> fields=ParseWLIDHeader(res.GetSingleHeader("WWW-Authenticate"));

            //check field existance
            if (!fields.ContainsKey("realm")) throw new ActiveAuthException("WLID1.0 header was expected to contain a realm param.");
            if (!fields.ContainsKey("fault")) Global.RO.Debug("WLID1.0 header does not contain the optional fault param."); //optional
            if (!fields.ContainsKey("policy")) throw new ActiveAuthException("WLID1.0 header was expected to contain a policy param.");
            if (!fields.ContainsKey("ver")) throw new ActiveAuthException("WLID1.0 header was expected to contain a ver param.");

            //check field values
            if (fields["realm"]!="WindowsLive") throw new ActiveAuthException("WLID1.0 header had the wrong realm: "+fields["realm"]);

            //int fault=(int)Hexer.fromhex(fields["fault"]);
            //if (res.Status>=400 && fault==0) throw new System.Exception("WLID1.0 header had 0 fault param even though status was an error.");
            //else if (res.Status<300 && fault!=0) throw new System.Exception("WLID1.0 header had a non-0 fault param for an passing status.");

            string policy=fields["policy"].ToLower();
            if (!(policy=="mbi_key_old" || policy=="lbi" || policy=="mbi" || policy=="hbi" || policy=="hbi_60sectest" || policy=="hbi_ssl")) throw new Exception("WLID1.0 header had an unknown policy: "+policy);

            if (fields["ver"].Length<3) throw new ActiveAuthException("WLID1.0 ver param is too short.");
            if (fields["ver"].Length>14) throw new ActiveAuthException("WLID1.0 ver param is too long.");

            //check total count
            if (fields.Count<3 || fields.Count>4) throw new ActiveAuthException("WLID1.0 header has an unexpected number of parameters: "+fields.Count);

            return fields;
        }

        /// <summary>
        /// WWW-Authenticate value to extract the WLID1.0 parameters
        /// example: WLID1.0 realm="WindowsLive", fault="0x00000000", policy="mbi", ver="4.0.1532.0"
        /// </summary>
        public static Dictionary<string,string> ParseWLIDHeader(string headerValue)
        {
            Dictionary<string,string> dic=new Dictionary<string,string>();

            //WLID1.0 part
            string str=headerValue.Trim();
            if (str.Length<7) throw new ActiveAuthException("Header isn't long enough to be type WLID1.0");
            string headerTypePhrase=str.Substring(0,7);
            if (headerTypePhrase!="WLID1.0") throw new ActiveAuthException("Header isn't type WLID1.0");
            str=str.Substring(8);

            //params part
            int phase=0;
            string keyParse="";
            string valParse="";
            foreach (char c in str)
            {
                if (phase==0) //looking for key
                {
                    if (!(c==' ' || c==','))
                    {
                        phase=1;
                        keyParse+=c;
                    }
                }
                else if (phase==1) //parsing key
                {
                    if (c=='=')
                        phase=2;
                    else
                        keyParse+=c;
                }
                else if (phase==2) //looking for opening quote
                {
                    if (c=='"')
                        phase=3;
                    else
                        phase=0;
                }
                else if (phase==3) //parsing value
                {
                    if (c=='"') //hit closing quote
                    {
                        phase=0;

                        dic.Add(keyParse,valParse);
                        keyParse="";
                        valParse="";
                    }
                    else //part of val
                        valParse+=c;
                }
            }

            return dic;
        }

        #endregion //Public Static Helpers

        #region Public Methods

        /// <summary>
        /// Uses GET method to retrieve a page.  Gets a passport ticket and uses WLID1.0 auth if needed and able.
        /// </summary>
        /// <param name="uri">example: /somewhere/page.html</param>
        public HttpClient.Response GetPageResponse(string uri)
        {
            HttpClient.Request req=new HttpClient.Request(server, uri);
            return DoPageRequest(req);
        }

        /// <summary>
        /// Uses POST to send data to and retrieve a page.  Gets a passport ticket and uses WLID1.0 auth if needed and able.
        /// </summary>
        /// <param name="uri">example: /something/greatness.php</param>
        /// <param name="content">The content to send (can be null)</param>
        /// <param name="contentType">The type of the content to send (can be null).  Example: text/html</param>
        public HttpClient.Response PostPageRequest(string uri, byte []content, string contentType)
        {
            HttpClient.Request req=new HttpClient.Request(server, uri);
            req.Method="POST";
            if (content!=null) req.SetContentLengthAndBody(content);
            if (contentType!=null) req.OtherHeaders.AddLast("Content-Type: "+contentType);
            return DoPageRequest(req);
        }
        public HttpClient.Response PostPageRequest(string uri, string content, string contentType)
        {
            if (content==null) return PostPageRequest(uri,(byte[])null,contentType);
            else return PostPageRequest(uri,ByteEncoding.Instance.GetBytes(content),contentType);
        }

        #endregion //Public Methods

        #region Internals

        //connection
        string server;
        ushort port;
        HttpClient http;

        //does the actual work of making a request and getting a ticket if needed
        private HttpClient.Response DoPageRequest(HttpClient.Request req)
        {
            //If we have no ticket, make an unauthenticated request first
            if (PassportTicket.Length==0)
            {
                HttpClient.Response res;
                http.SendRequest(req);
                res=http.GetResponse();

                CheckMinimalResponseHeaders(res);
                if (res==null) throw new ActiveAuthException("Did not get a response from initial "+req.Method+" request to "+server+":"+port+", uri: "+req.URI);
                if (res.Status==200) return res;

                //If we got a 401, we need to get a ticket and try again using wlid
                if (res.Status!=401) return res;
                Dictionary<string,string> wlidFields=CheckWLIDHeader(res);

                if (PassportName.Length==0 || PassportPassword.Length==0) throw new ActiveAuthException("Got 401+WLID header.  Can't continue with request because a passport username and password are required for "+req.Method+" to: "+server+":"+port+", uri: "+req.URI);
                string policy=wlidFields["policy"];
                PassportTicket=AuthClientBase.GetAAPassportTicket(PassportName, PassportPassword, policy);
            }

            //We have a ticket, so try the request using a WLID1.0
            {
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+PassportTicket);
                http.SendRequest(req);

                return http.GetResponse();
            }
        }

        #endregion //Internals
    };
}
