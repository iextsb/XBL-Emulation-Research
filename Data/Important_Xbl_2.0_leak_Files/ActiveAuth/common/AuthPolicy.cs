// 
// AuthPolicy.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Module
// Xbox Online Service
//
// Policy class. Handles flow of request and checks.
//
// Author: kgoodier 6/2007
//

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;
using System.Data;
using System.Data.SqlClient;

using System.Security.Cryptography.X509Certificates;
using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.service;

namespace xonline.server.activeauth.common
{
     [Flags]
    internal enum ActiveAuthMethod
    {
        NOTSPECIFIED      = 0x00,
        NONE              = 0x01,
        WLID10            = 0x02,
        XBL10             = 0x04,
        XBL20             = 0x08,
        X509WP            = 0x10,
        X509MUTUAL        = 0x20,
        X509TRUSTEDMUTUAL = 0x40,
        UNKNOWN           = 0x40000000
    }

    // -----------------------------------------------------------------------------------
    // ApiPolicy class holds information about the policy required for a request to a specific 
    // api.
    // -----------------------------------------------------------------------------------
    internal class ApiPolicy
    {
        // 
        // Properties
        //

        // Is this policy OK to use?
        public bool IsValid
        {
            get { return _PolicyIdKey != null; }
        }

        // Is this a Regex policy?
        public bool IsRegexPolicy
        {
            get { return null != _PolicyRegex; }
        }

        // The parsed URL key provided by the application. This is how we look up a policy.
        public string PolicyIdKey
        {
            get { return _PolicyIdKey; }
        }

        public Regex PolicyRegex
        {
            get { return _PolicyRegex; }
        }

        // Does this api require authentication? That means it needs a Passport ticket and 
        // needs the PUID in the ActiveAuthInfo.
        public bool RequiresAuthentication
        {
            get { return _RequiresAuthentication; }
        }

        // What level of authentication does this api need? This should be "LBI", "MBI", or 
        // "HBI", for instance.
        public string AuthenticationPolicy
        {
            get { return _AuthenticationPolicy; }
        }

        // What type of Authorization Header is required
        // Currently "XBL1.0" is the only special case.  "WLID1.0" is the default when Authentication is required.
        // Others could be supported in the future.
        public string AuthorizationHeader
        {
            get { return _AuthorizationHeader; }
        }

        // Does this api require SSL between the client & module?
        public bool RequiresSsl
        {
            get { return _RequiresSsl; }
        }

        // Does this api need anti-dos checks?
        public bool AntiDosEnabled
        {
            get { return _AntiDosEnabled; }
        }

        // Does this api require a WP ClientCert? Only applies when authentication is required.
        public bool RequiresWPClientCert
        {
            get { return _RequiresWPClientCert; }
        }

        // Does this api require a MachineId? Only applies when authentication is required.
        public bool RequiresMachineId
        {
            get { return _RequiresMachineId; }
        }

        // Does this api require a valid XUID? Only applies when authentication is required.
        public bool RequiresXuid
        {
            get { return _RequiresXuid; }
        }

        // Does this api have throttling limits configured?
        public bool ThrottleEnabled
        {
            get { return _ThrottleEnabled; }
        }

        // Throttle: number of seconds for the half-life decay
        public int ThrottleHalfLifeSeconds
        {
            get { return _ThrottleHalfLifeSeconds; }
        }

        // Throttle: request threshold when throttling kicks in
        public int ThrottleThreshold
        {
            get { return _ThrottleThreshold; }
        }

        // Perfcounter-safe version of policy id key
        public string PolicyIdKeyForPerf
        {
            get { return _PolicyIdKeyForPerf; }
        }

        // Xbanc-safe version of policy id key. Keep it short!
        public string PolicyIdKeyForXbanc
        {
            get { return _PolicyIdKeyForXbanc; }
        }

        // Which types of authentication are permitted for this policy. This is a breaking
        // change from how things have been done in the past and deprecates many other
        // fields in this class.
        public ActiveAuthMethod AllowedAuthMethods
        {
            get { return _AllowedAuthMethods; }
        }

        // 
        // Methods
        //

        // What Auth Instance is this intended for?
        public string AuthInstance
        {
            get { return _AuthInstance; }
        }

        //What environment is this auth policy for?
        public string AuthEnvironment
        {
            get { return _AuthEnvironment; }
        }

        public HybridDictionary AllowListHeaderSetIncoming
        {
            get
            {
                return _AllowlistHeaderSetIncoming;
            }
        }

        public HybridDictionary AllowListHeaderSetOutgoing
        {
            get
            {
                return _AllowlistHeaderSetOutgoing;
            }
        }

        public void AddAllowedPartnerId(Guid partnerId)
        {
            _AllowedPartnerIds.Add(partnerId);
        }

        public bool IsPartnerAllowed(Guid partnerId)
        {
            return _AllowedPartnerIds.Contains(partnerId);
        }

        // Regex Ordering?
        public int RegexOrder
        {
            get { return _RegexOrder; }
        }

        public string HostNameMapping
        {
            get { return _HostNameMapping; }
        }

        public int MaxUrlLength
        {
            get { return _MaxUrlLength; }
        }

        public int MaxContentLength
        {
            get { return _MaxContentLength; }
        }

        public int MaxQueryStringLength
        {
            get { return _MaxQueryStringLength; }
        }

        internal ApiPolicy()
        {
            _PolicyIdKey = null;
        }

        internal ApiPolicy(
            string key,
            bool requiresAuth,
            string authPolicy,
            string authHeader,
            bool ssl,
            bool antiDos,
            bool xuid,
            bool wpClientCert,
            bool machineId,
            bool throttle,
            int throttleHalfLife,
            int throttleThreshold,
            string allowedAuthMethodsOrig,
            string authInstance,
            string authEnvironment,
            string allowListHeaderIncoming,
            string allowListHeaderOutgoing,
            int iRegexOrder,
            string hostnamemapping,
            int maxurllength,
            int maxcontentlength,
            int maxquerystringlength
            )
        {
            _PolicyIdKey = key;
            _RequiresAuthentication = requiresAuth;
            _AuthenticationPolicy = authPolicy;
            _AuthorizationHeader = authHeader;
            _RequiresSsl = ssl;
            _AntiDosEnabled = antiDos;
            _RequiresXuid = xuid;
            _RequiresWPClientCert = wpClientCert;
            _RequiresMachineId = machineId;
            _ThrottleEnabled = throttle;
            _ThrottleHalfLifeSeconds = throttleHalfLife;
            _ThrottleThreshold = throttleThreshold;
            _AllowedAuthMethods = ParseAllowedAuthMethods(allowedAuthMethodsOrig);
            _AuthInstance = authInstance.ToLower();
            _AuthEnvironment = authEnvironment;

            //Convert comma delimited list of headers into dictionary
            //These are rovided per policy
            _AllowlistHeaderSetIncoming =  GetAllowlistHeaders(allowListHeaderIncoming);
            _AllowlistHeaderSetOutgoing =  GetAllowlistHeaders(allowListHeaderOutgoing);

            _PolicyIdKeyForPerf = _PolicyIdKey.Replace('/', '\\');
            // Instance name must be <= 127 chars
            if (_PolicyIdKeyForPerf.Length > 127)
            {
                _PolicyIdKeyForPerf = _PolicyIdKeyForPerf.Substring(0, 127);
            }

            // ok for now. maybe shorter if we can?
            _PolicyIdKeyForXbanc = _PolicyIdKeyForPerf;
            _AllowedPartnerIds = new List<Guid>();

            _RegexOrder = iRegexOrder;
            if (0 != iRegexOrder)
            {
                try
                {
                    _PolicyRegex = new Regex(key, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                }
                catch
                {   // Not a valid Regex expression, invalidate this policy
                    _PolicyIdKey = null;
                }
            }

            _HostNameMapping = hostnamemapping;
            _MaxUrlLength = maxurllength;
            _MaxContentLength = maxcontentlength;
            _MaxQueryStringLength = maxquerystringlength;
        }

        // -------------------------------------------------------------------------
        // GetAllowlistHeaders - given a delimited list of header names, split them up 
        // into a dictionary of allowed http headers. Any other headers sent in the request 
        // will be blocked.
        // -------------------------------------------------------------------------
        public static HybridDictionary GetAllowlistHeaders(string allHeaders)
        {
            string[] allowlistHdrArray = null;
            HybridDictionary allowlistHeaderSet = null;

            if (!String.IsNullOrEmpty(allHeaders))
            {

                // Build the allowlisted forward headers.
                //
                // Don't set "connection", "host", or "content-length" explicitly
                // or else WebClient will likely throw an exception. If you set
                // "data", it seems there will be a duplicate for the client,
                // which is bad.
                //
                allowlistHdrArray = allHeaders.Split(
                        new char[] { ',', ';' }
                        );

                // Create a case-insensitive dictionary of the appropriate size
                allowlistHeaderSet = new HybridDictionary(
                    allowlistHdrArray.Length,
                    true
                    );

                // Fill in the dictionariy with the allowlist members
                foreach (string hdr in allowlistHdrArray)
                {
                    // Put it in the hybriddictionary.  Depending on how many
                    // entries we have, the hybrid dictionary will use either the
                    // hashtable or ListDictionary implementation to make our
                    // lookups faster.

                    string newEntry = hdr.Trim().ToLower();

                    // Exclude "bad" headers. These are internal ones like "AuthZ" and 
                    // "HttpAuthData" that no one should ever place in the allowlist setting, but 
                    // if they do, we'll ignore it.
                    if (XHttpHdr.IsKnownInternalHeader(newEntry))
                    {
                        Trace.High("InitializeAllowlistHeaders: {0} not allowed", newEntry);
                        continue;
                    }

                    Trace.Normal("InitializeAllowlistHeaders: {0}", newEntry);
                    allowlistHeaderSet[newEntry] = 1;
                }
            }
            else
            {
                allowlistHeaderSet = new HybridDictionary(true);
            }

            // Make sure content-type is included in the allowlist so that 
            // GatewayRequest.BeginProcessRequest will set the content-type properly
            if (!allowlistHeaderSet.Contains("content-type"))
            {
                allowlistHeaderSet["content-type"] = 1;
            }
            // Make sure content-length is included in the allowlist so that 
            // GatewayRequest.BeginProcessRequest will set the content-type properly
            if (!allowlistHeaderSet.Contains("content-length"))
            {
                allowlistHeaderSet["content-length"] = 1;
            }
            // Make sure connection is NOT included in the allowlist per RFC:
            // http://www.w3.org/Protocols/rfc2616/rfc2616-sec14.html
            // The Connection general-header field allows the sender to specify options that are desired for that particular connection and MUST NOT be communicated by proxies over further connections.
            // The Connection header has the following grammar: 
            //       Connection = "Connection" ":" 1#(connection-token)
            //       connection-token  = token        
            if (allowlistHeaderSet.Contains("connection"))
            {
                allowlistHeaderSet.Remove("connection");
                Xom.NtEvent(XEvent.Id.AAGW_CONFIG_INVALID_ALLOWLISTENTRY, "Invalid AllowList entry ({0})", "connection");
            }

            // Swap in the new settings
            return allowlistHeaderSet;
        }

        public bool IsClientAllowed(ActiveAuthMethod clientAuthMethods)
        {
            if (AllowedAuthMethods != ActiveAuthMethod.NOTSPECIFIED)
            {
                // Changing this so that the client just needs one of the allowed auth methods
                // but can be using multiple.
                // This should not be a functional change from current usages but will support the case
                // where the client is using both a WP cert (X509WP) and sending WLID compact ticker (WLID1.0)
                // For the case were allowed auth methods contains WLID1.0 but not X509WP (or vice versa)
                // The X509WP is extra, but it's use should not result in 401 Unauthorized.
                // Before: return ((clientAuthMethods & AllowedAuthMethods) == clientAuthMethods);
                return (0 != (clientAuthMethods & AllowedAuthMethods));
            }
            else
            {
                return true;
            }
        }

        private ActiveAuthMethod ParseAllowedAuthMethods(string allowedAuthMethods)
        {
            if (String.IsNullOrEmpty(allowedAuthMethods))
                return ActiveAuthMethod.NOTSPECIFIED;

            ActiveAuthMethod allMethods = ActiveAuthMethod.NOTSPECIFIED;
            string[] tokens = allowedAuthMethods.Split(new char[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string invalidMethods = null;

            for (int i = 0; i < tokens.Length; i++)
            {
                string methodStr = tokens[i].ToUpper().Trim();
                try
                {
                    ActiveAuthMethod method = (ActiveAuthMethod)Enum.Parse(
                        typeof(ActiveAuthMethod),
                        methodStr);
                    allMethods |= method;
                }
                catch (Exception)
                {
                    // we did not recognize an auth method, set the unknown flag
                    allMethods |= ActiveAuthMethod.UNKNOWN;

                    Trace.Error("ParseAllowedAuthMethods: invalid token '{0}' in input '{1}'",
                        tokens[i], allowedAuthMethods);

                    if (invalidMethods == null)
                    {
                        invalidMethods = tokens[i];
                    }
                    else
                    {
                        invalidMethods += ", " + tokens[i];
                    }
                }
            }

            // Event if there were any invalid methods
            if (!String.IsNullOrEmpty(invalidMethods))
            {
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_WARNING,
                    "A policy contains invalid AuthMethods, the policy will be kept with the invalid methods ignored:\n" +
                    "  Policy Key : {0}\n" +
                    "  AuthMethods : {1}\n" +
                    "  Invalid : {2}"
                    , _PolicyIdKey, allowedAuthMethods, invalidMethods);
            }

            return allMethods;
        }

        public override string ToString()
        {
            string s;
            s = String.Format(
                "ApiPolicy[Key={0}, AuthReq={1}, AuthPolicy={2}, SSL={3}{4}{5}{6}{7}], Environment={8}, Instance={9}",
                _PolicyIdKey,
                _RequiresAuthentication,
                _AuthenticationPolicy,
                _RequiresSsl,
                _AntiDosEnabled ? ", AntiDos" : "",
                _RequiresXuid ? ", XuidReq" : "",
                _RequiresWPClientCert ? ", WP" : "",
                IsRegexPolicy ? ", Regular Expression:" + _RegexOrder.ToString() : "",
                _AuthEnvironment,
                _AuthInstance
                );
            if (_ThrottleEnabled)
            {
                s += String.Format(
                    ", Throttle[threshold={0}, hl={1} sec]",
                    _ThrottleThreshold,
                    _ThrottleHalfLifeSeconds);
            }
            if (_AllowedAuthMethods != ActiveAuthMethod.NOTSPECIFIED)
            {
                s += String.Format(
                    ", Allowed[{0}]",
                    _AllowedAuthMethods);
            }
            return s;
        }

        // 
        // Members
        //

        private string _PolicyIdKey;
        private string _PolicyIdKeyForPerf;
        private string _PolicyIdKeyForXbanc;

        private bool _RequiresAuthentication;
        private string _AuthenticationPolicy;
        private string _AuthorizationHeader;
        private bool _RequiresSsl;
        private bool _AntiDosEnabled;
        private bool _RequiresWPClientCert;
        private bool _RequiresMachineId;
        private bool _RequiresXuid;
        private bool _ThrottleEnabled;
        private int _ThrottleHalfLifeSeconds;
        private int _ThrottleThreshold;
        private ActiveAuthMethod _AllowedAuthMethods;
        private string _AuthEnvironment;
        private string _AuthInstance;

        private HybridDictionary _AllowlistHeaderSetIncoming;
        private HybridDictionary _AllowlistHeaderSetOutgoing;

        private List<Guid> _AllowedPartnerIds;

        private int _RegexOrder;
        private Regex _PolicyRegex = null;

        private string _HostNameMapping;
        private int _MaxUrlLength;
        private int _MaxContentLength;
        private int _MaxQueryStringLength;
    }

    // -----------------------------------------------------------------------------------
    // PolicyManager holds all policy objects. It is responsible for creating, initializing, 
    // reloading, and distributing them. You know, managing them.
    // -----------------------------------------------------------------------------------
    public class PolicyManager
    {
        private Dictionary<string, ApiPolicy> _PolicyStore;
        private RegexPolicyStore _RegexPolicyStore;

        internal int Count
        {
            get { return _PolicyStore != null ? _PolicyStore.Count : 0; }
        }

        internal PolicyManager()
        {
            int count = Reload();
            if (count == 0)
            {
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_WARNING,
                             "No policies were loaded. This means the active auth module " +
                             "will be largely useless. Please check the NPDB table " +
                             "t_activeauth_policies. The xmgmt command \"reload\" can " +
                             "be used to reload the policies from this table.");
            }
        }

        // -------------------------------------------------------------------------------
        // LookupPolicy - given a policy id key (parsed url), returns the corresponding 
        // ApiPolicy. Returns null if one can't be found.
        // -------------------------------------------------------------------------------
        internal ApiPolicy LookupPolicy(string policyIdKey)
        {
            ApiPolicy p = null;
            if (!_PolicyStore.TryGetValue(policyIdKey, out p))
            {   // Exact path lookup failed, try Regex lookup

                if (!_RegexPolicyStore.TryGetValue(policyIdKey, out p))
                {
                    Trace.High("PolicyManager.LookupPolicy: {0} not found", policyIdKey);
                }
            }

            return p;
        }

        // -------------------------------------------------------------------------------
        // GetPolicyIdKey - Ensures a policy Id key always begins with '/'
        // -------------------------------------------------------------------------------
        internal static string GetUrlPrefixedPolicyIdKey(string policyIdKey)
        {
            string sanitizedPolicyId = String.Format("{0}{1}",
                policyIdKey.StartsWith("/") ? "" : "/",
                policyIdKey);

            return sanitizedPolicyId;
        }

        // -------------------------------------------------------------------------------
        // Reload - reloads all policies from NPDB and atomically swaps them with the current 
        // policy set. Returns the number of policies loaded.
        // -------------------------------------------------------------------------------
        internal int Reload()
        {
            Trace.High("PolicyManager.Reload: Reloading policy");

            // Case-insensitive comparisons
            Dictionary<string, ApiPolicy> policyStore;
            policyStore = new Dictionary<string, ApiPolicy>(StringComparer.CurrentCultureIgnoreCase);

            RegexPolicyStore regexPolicyStore = new RegexPolicyStore();

            try
            {
                using (SqlConnection conn = new SqlConnection(ConfigUtil.NpdbConnectionString))
                {
                    conn.Open();

                    using (SqlCommand cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "p_activeauth_get_policies_v2";
                        cmd.CommandType = CommandType.StoredProcedure;

                        SqlParameter param = new SqlParameter("@vc_instance", SqlDbType.VarChar, 64);
                        param.Value = AuthConfig.InstanceName.ToLower();
                        cmd.Parameters.Add(param);

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            ApiPolicy p;
                            int o_vc_policy_key = r.GetOrdinal("vc_policy_key");
                            int o_b_requires_authentication = r.GetOrdinal("b_requires_authentication");
                            int o_vc_auth_policy = r.GetOrdinal("vc_auth_policy");
                            int o_vc_auth_header = r.GetOrdinal("vc_auth_header");
                            int o_b_ssl = r.GetOrdinal("b_ssl");
                            int o_b_antidos = r.GetOrdinal("b_antidos");
                            int o_b_requires_xuid = r.GetOrdinal("b_requires_xuid");
                            int o_b_requires_clientcert = r.GetOrdinal("b_requires_clientcert");
                            int o_b_requires_machineid = r.GetOrdinal("b_requires_machineid");
                            int o_b_throttle = r.GetOrdinal("b_throttle");
                            int o_i_throttle_halflife_seconds = r.GetOrdinal("i_throttle_halflife_seconds");
                            int o_i_throttle_threshold = r.GetOrdinal("i_throttle_threshold");

                            int o_vc_allowed_auth_methods;
                            try { o_vc_allowed_auth_methods = r.GetOrdinal("vc_allowed_auth_methods"); }
                            catch (IndexOutOfRangeException) { o_vc_allowed_auth_methods = -1; }

                            int o_vc_instance = r.GetOrdinal("vc_instance");
                            int o_vc_environment = r.GetOrdinal("vc_environment");

                            int o_vc_allowlistheaderincoming = r.GetOrdinal("vc_allowlistheadersincoming");
                            int o_vc_allowlistheaderoutgoing = r.GetOrdinal("vc_allowlistheadersoutgoing");
                            int o_i_regex_order = r.GetOrdinal("i_regex_order");
                            int o_vc_hostnamemapping = r.GetOrdinal("vc_hostnamemapping");
                            int o_i_maxurllength_order = r.GetOrdinal("i_max_url_length");
                            int o_i_maxcontentlength_order = r.GetOrdinal("i_max_content_length");
                            int o_i_maxquerystringlength_order = r.GetOrdinal("i_max_query_string_length");

                            while (r.Read())
                            {
                                // (key, requiresAuth, authPolicy, requiresSsl, antiDos)
                                p = new ApiPolicy(
                                    r.GetString(o_vc_policy_key),
                                    r.GetBoolean(o_b_requires_authentication),
                                    r.IsDBNull(o_vc_auth_policy) ? null : r.GetString(o_vc_auth_policy),
                                    r.IsDBNull(o_vc_auth_header) ? null : r.GetString(o_vc_auth_header),
                                    r.GetBoolean(o_b_ssl),
                                    r.GetBoolean(o_b_antidos),
                                    r.GetBoolean(o_b_requires_xuid),
                                    r.GetBoolean(o_b_requires_clientcert),  // really "wp client cert"...
                                    r.GetBoolean(o_b_requires_machineid),
                                    r.GetBoolean(o_b_throttle),
                                    r.IsDBNull(o_i_throttle_halflife_seconds) ? 0 : r.GetInt32(o_i_throttle_halflife_seconds),
                                    r.IsDBNull(o_i_throttle_threshold) ? 0 : r.GetInt32(o_i_throttle_threshold),
                                    o_vc_allowed_auth_methods == -1 || r.IsDBNull(o_vc_allowed_auth_methods) ? null : r.GetString(o_vc_allowed_auth_methods),
                                    r.IsDBNull(o_vc_instance) ?  null : r.GetString(o_vc_instance),
                                    r.IsDBNull(o_vc_environment) ? null : r.GetString(o_vc_environment),
                                    r.IsDBNull(o_vc_allowlistheaderincoming) ? null : r.GetString(o_vc_allowlistheaderincoming),
                                    r.IsDBNull(o_vc_allowlistheaderoutgoing) ? null : r.GetString(o_vc_allowlistheaderoutgoing),
                                    r.GetInt16(o_i_regex_order),
                                    r.IsDBNull(o_vc_hostnamemapping) ? null : r.GetString(o_vc_hostnamemapping),
                                    r.IsDBNull(o_i_maxurllength_order) ? 0 : r.GetInt32(o_i_maxurllength_order),
                                    r.IsDBNull(o_i_maxcontentlength_order) ? 0 : r.GetInt32(o_i_maxcontentlength_order),
                                    r.IsDBNull(o_i_maxquerystringlength_order) ? 0 : r.GetInt32(o_i_maxquerystringlength_order)
                                    );

                                if (p.IsValid)
                                {
                                    Trace.Low("  {0}", p.ToString());
                                    
                                    string sanitizedPolicyId = GetUrlPrefixedPolicyIdKey(p.PolicyIdKey);
                                    
                                    if (!p.IsRegexPolicy)
                                    {
                                        if (policyStore.ContainsKey(sanitizedPolicyId))
                                        {
                                            Trace.High("Adding Duplicate Key : overrides existing key {0}", p.ToString());
                                        }

                                        policyStore[sanitizedPolicyId] = p;
                                    }
                                    else
                                    {
                                        // For Regex policies we want the unaltered policy key, prefixing a '/' messes with the regex meaning of the expression
                                        regexPolicyStore.Add(p.PolicyIdKey, p);
                                    }

                                    // Force perf counter instance to be created at this 
                                    // point, instead of waiting for the first request of this 
                                    // policy to come in.
                                    //ModulePerPolicyCounters counter = ModulePerPolicyCounters.Counters[p.PolicyIdKeyForPerf];

                                }
                            }
                        }
                    }

                    using (SqlCommand cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "p_activeauth_business_partner_connection_policy_get";
                        cmd.CommandType = CommandType.StoredProcedure;

                        // no params

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {

                            int o_vc_policy_key = r.GetOrdinal("vc_policy_key");
                            int o_vc_partner_sg_cert = r.GetOrdinal("uid_business_partner_id");

                            while (r.Read())
                            {
                                ApiPolicy p = null;
                                
                                string sanitizedPolicyId = GetUrlPrefixedPolicyIdKey(r.GetString(o_vc_policy_key));

                                policyStore.TryGetValue(sanitizedPolicyId, out p);

                                if (p != null)
                                {
                                    p.AddAllowedPartnerId(r.GetGuid(o_vc_partner_sg_cert));
                                }
                            }
                        }
                    }
                }

                // We're going to very quickly swap out the global dictionary holding our 
                // policies with the local copy. Using the Interlocked.Exchange will ensure we 
                // have a memory barrier.

                Interlocked.Exchange(ref _PolicyStore, policyStore);
                Interlocked.Exchange(ref _RegexPolicyStore, regexPolicyStore);

            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.AAM_CONFIG_ERROR, e,
                    "Error reloading policies in PolicyManager.Reload()."
                );

                throw;
            }

            return policyStore.Count;
        }

        // -------------------------------------------------------------------------------
        // ListPolicies - return a human-readable list of policies
        // -------------------------------------------------------------------------------
        internal string ListPolicies(string instance)
        {
            // Local copy of store to prevent exchanges from underneath us
            Dictionary<string, ApiPolicy> policyStore = _PolicyStore;
            RegexPolicyStore regexPolicyStore = _RegexPolicyStore;

            if (policyStore == null)
            {
                return "The list of policies has not been loaded yet.";
            }

            StringBuilder sb = new StringBuilder();

            int count = policyStore.Count;

            foreach (KeyValuePair<string, ApiPolicy> kvp in policyStore)
            {
                sb.Append(kvp.Value.ToString() + "\r\n");
            }
            foreach (KeyValuePair<string, List<ApiPolicy>> kvpregex in regexPolicyStore)
            {
                sb.Append("\tREGEX Key [");
                sb.Append(kvpregex.Key + "]\r\n");
                foreach (ApiPolicy p in kvpregex.Value)
                {
                    sb.Append(p.ToString() + "\r\n");
                    count++;
                }
            }

            sb.AppendFormat("Number of policies: {0}", count);

            return sb.ToString();
        }
    }

    // -----------------------------------------------------------------------------------
    // RegexPolicyStore class holds all the polices marked as regex policies 
    // and methods to manage and test matches 
    // -----------------------------------------------------------------------------------
    internal class RegexPolicyStore : IEnumerable
    {
        static private char startofstringanchor = '^';
        static private char[] regexchars = new char[] { '[', '^', '\\', '*', '+', '?', '|', '#', '{', '$' };
        private Dictionary<string, List<ApiPolicy>> store;

        public RegexPolicyStore()
        {
            this.store = new Dictionary<string, List<ApiPolicy>>(StringComparer.CurrentCultureIgnoreCase);
        }

        public void Add(string keyseed, ApiPolicy p)
        {
            List<ApiPolicy> apiPolicies = null;
            string key = GetKey(keyseed);

            if (this.store.TryGetValue(key, out apiPolicies))
            {
                bool addToEndOfList = true;

                foreach (ApiPolicy lhs in apiPolicies)
                {
                    if (lhs.RegexOrder > p.RegexOrder)
                    {
                        apiPolicies.Insert(apiPolicies.IndexOf(lhs), p);
                        addToEndOfList = false;
                        break;
                    }
                }
                if (addToEndOfList)
                {
                    apiPolicies.Add(p);
                }
            }
            else
            {
                apiPolicies = new List<ApiPolicy>();
                apiPolicies.Add(p);
                this.store.Add(key, apiPolicies);
            }
        }

        public IEnumerator GetEnumerator()
        {
            return this.store.GetEnumerator();
        }

        // -------------------------------------------------------------------------------
        // TryGetValue - Check for a matching Regex for the given path by
        // First, checking if there a Policy Store Key for this "path"
        // Second, checking the string.Empty list
        // -------------------------------------------------------------------------------
        public bool TryGetValue(string path, out ApiPolicy p)
        {
            List<ApiPolicy> apiPolicies = null;

            // See if there' s a Regex list for the Policy Store Key for this "path"
            if (this.store.TryGetValue(GetKey(path), out apiPolicies))
            {
                p = TryGetPolicyFromList(apiPolicies, path);
                if (null != p)
                {
                    return true;
                }
            }

            // Try with the string.Empty list
            this.store.TryGetValue(string.Empty, out apiPolicies);
            p = TryGetPolicyFromList(apiPolicies, path);

            return (null != p);
        }

        protected ApiPolicy TryGetPolicyFromList(List<ApiPolicy> apiPolicies, string path)
        {
            if (null != apiPolicies)
            {   // Check each Regex for a match
                foreach (ApiPolicy policy in apiPolicies)
                {
                    if (policy.PolicyRegex.IsMatch(path))
                    {
                        return policy;
                    }
                }
            }
            return null;
        }

        // Key seed should be of the form "/abc..." including some regex characters
        // and may start with the regex start of line anchor '^'
        static protected string GetKey(string keyseed)
        {
            string key = string.Empty;

            // start after the '/' and after the start of line anchor if present
            int start = (keyseed[0] == startofstringanchor) ? 1 : 0;
            int idx = keyseed.IndexOf("/", start+1);

            if (-1 < idx)
            {
                key = keyseed.Substring(start, idx-start);
                if (-1 < key.IndexOfAny(regexchars))
                {
                    key = string.Empty;
                }
            }

            return key;
        }
    }

}

