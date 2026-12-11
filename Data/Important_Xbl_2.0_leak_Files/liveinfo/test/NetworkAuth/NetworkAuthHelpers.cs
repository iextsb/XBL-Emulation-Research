using System;
using System.Linq;
using System.Collections;
using ServerTestFramework.LiveService;
using ServerTestFramework.Database;
using System.Data.SqlClient;
using System.Data;
using xonline.common.protocol;
using System.Collections.Generic;
using ServerTestFramework.LiveService.LiveInfo;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using System.Text;
using xonline.common.sql.webstore;
using xonline.common.config;
using System.Net;

namespace LiveInfo.NetworkAuthorization
{
    public class NetworkAuth
    {
        private static Npdb npdb = null;
        public static Npdb Npdb
        {
            get
            {                
                if (npdb == null)
                {
                    npdb = new Npdb();
                    npdb.ConnectToServer();
                }

                return npdb;
            }
        }

        public static WSClient SecDB
        {
            get
            {
                return new WSClient(ConfigUtil.SecDbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);
            }
        }

        public static readonly String BaseAppliesToUri = "http://test.xbox.com";

        public static Guid GenerateBusinessPartner(UInt32 titleId)
        {
            Guid businessPartnerId = Guid.NewGuid();
            String cert = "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";
            String tokenType = "urn:oasis:names:tc:SAML:2.0:assertion";
            String appliesToUri = String.Format("{0}/{1}", BaseAppliesToUri, businessPartnerId);
            String claimUri = String.Format("{0}/NetworkAuthTestClaim", appliesToUri);

            StringBuilder sql = new StringBuilder();
            sql.AppendFormat("insert into t_sts_business_partner (uid_business_partner_id, vc_friendly_name, vc_anonymizing_salt, b_private) values('{0}', 'TestBusinessPartner_{0}', '', '')\n", businessPartnerId);
            sql.AppendFormat("insert into t_sts_business_partner_connection_info (uid_business_partner_id, vc_friendly_name, vc_partner_sg_cert) values ('{0}', 'BusinessPartnerConnectionInfo_{0}', '{1}')\n", businessPartnerId, cert);
            sql.AppendFormat("insert into t_sts_claim (vc_claim_uri, vc_friendly_title, vc_friendly_description, b_encrypted, b_private, b_anonymized, vc_value_type) values ('{0}', 'NetworkAuthTestClaim', 'TestClaim Used by NetworkAuth Tests', 0, 0, 0, '')\n", claimUri);
            sql.AppendFormat("insert into t_sts_applies_to (vc_applies_to_uri, vc_applies_to_cert, t_validity_interval, uid_business_partner_id, vc_token_type_uri) values ('{0}', '{1}', '04:00', '{2}', '{3}')\n", appliesToUri, cert, businessPartnerId, tokenType);
            sql.AppendFormat("insert into t_sts_applies_to_claim (vc_applies_to_uri, vc_claim_uri, b_required) values ('{0}', '{1}', 0)\n", appliesToUri, claimUri);

            using (var client = SecDB)
            {
                client.CommandSql = sql.ToString();
                client.ExecuteNonQuery();
            }

            return businessPartnerId;
        }

        public static List<NetworkAuthorizationListItem> GenerateEndpoints(UInt32 titleId, UInt32 endpointCount)
        {
            return GenerateEndpoints(titleId, endpointCount, 1, 0);
        }

        public static List<NetworkAuthorizationListItem> GenerateEndpoints(UInt32 titleId, UInt32 endpointCount, UInt32 businessPartnerCount)
        {
            return GenerateEndpoints(titleId, endpointCount, businessPartnerCount, 0);
        }

        public static List<NetworkAuthorizationListItem> GenerateEndpoints(UInt32 titleId, UInt32 endpointCount, UInt32 businessPartnerCount, Int32 endpointLength)
        {
            List<NetworkAuthorizationListItem> endpoints = new List<NetworkAuthorizationListItem>();

            for (int i = 0; i < businessPartnerCount; i++)
            {
                Guid businessPartnerId = GenerateBusinessPartner(titleId);

                if (i == 0)
                {
                    // Generate a business partner title relationship
                    StringBuilder sql = new StringBuilder();
                    sql.AppendFormat("insert into t_sts_business_partner_title (uid_business_partner_id, i_title_id) values ('{0}', 0x{1:X8})\n", businessPartnerId, titleId);

                    using (var client = SecDB)
                    {
                        client.CommandSql = sql.ToString();
                        client.ExecuteNonQuery();
                    }
                }

                for (int j = 0; j < endpointCount; j++)
                {
                    endpoints.Add(GenerateEndpoint(titleId, businessPartnerId, endpointLength));
                }
            }

            return endpoints;
        }

        public static NetworkAuthorizationListItem GenerateEndpoint(UInt32 titleId, Guid businessPartnerId, Int32 length)
        {
            return GenerateEndpoint(titleId, businessPartnerId, length, BaseAppliesToUri + "/" + businessPartnerId.ToString());
        }

        public static NetworkAuthorizationListItem GenerateEndpoint(UInt32 titleId, Guid businessPartnerId, Int32 length, String appliesTo)
        {
            Guid endpointId = Guid.NewGuid();
            String server = "www.xbox.com";
            UInt16 port = 80;
            String path = String.Format("/networkauthtest/{0}/{1}", businessPartnerId, endpointId);

            // This is not really accurate right now, each of the strings in the response has
            // different lengths for some reason (some are 200, some 255), so this is really 
            // just a random value right now.  I should update this eventually to be something
            // reasonable
            if (length != 0)
            {
                Int32 remainingBytes = length - server.Length - path.Length - appliesTo.Length;
                if (remainingBytes > 0)
                {
                    path += RandomEx.GlobalRandGen.GenerateRandomString("/", remainingBytes);
                }
            }

            NetworkAuthorizationListItem endpoint = new NetworkAuthorizationListItem
            {
                protocol = 1, // http
                port = port,
                server = server,
                serverLen = (ushort)server.Length,
                path = path,
                pathLen = (ushort)path.Length,
                appliesTo = appliesTo,
                appliesToLen = (ushort)appliesTo.Length,
            };

            PropEndpoint(titleId, endpoint, endpointId);

            return endpoint;
        }

        public static void PropEndpoint(UInt32 titleId, NetworkAuthorizationListItem endpoint)
        {
            PropEndpoint(titleId, endpoint, Guid.NewGuid());
        }

        public static void PropEndpoint(UInt32 titleId, NetworkAuthorizationListItem endpoint, Guid endpointId)
        {
            String protocol;
            switch (endpoint.protocol)
            {
                case 1:
                    protocol = "http";
                    break;
                case 2:
                    protocol = "https";
                    break;
                default:
                    protocol = endpoint.protocol.ToString();
                    break;
            }

            String appliesToString = endpoint.appliesTo == null ? "null" : "'" + endpoint.appliesTo + "'";
            String sql = String.Format(@"insert into t_sts_title_endpoint (uid_endpoint_id, i_title_id, vc_protocol, 
                                             i_port, i_from_ip, i_to_ip, vc_hostname, vc_path, vc_applies_to_uri) 
                                             values('{0}', 0x{1:X8}, '{2}', {3}, 0x{4:X}, 0x{5:X}, '{6}', '{7}', {8})",
                                       endpointId, titleId, protocol, endpoint.port, endpoint.fromIP,
                                       endpoint.toIP, endpoint.server, endpoint.path, appliesToString);

            using (var client = SecDB)
            {
                client.CommandSql = sql;
                client.ExecuteNonQuery();
            }
        }

        public static List<NetworkAuthorizationListItem> ReadEndpoints(UInt32 titleId)
        {
            List<NetworkAuthorizationListItem> endpoints = new List<NetworkAuthorizationListItem>();

            using (var client = SecDB)
            {
                client.StoredProc = "p_sts_title_endpoint_get_by_title";
                client.AddParameter("i_title_id", titleId);

                //client.CommandSql = String.Format(@"select * from t_sts_title_endpoint where i_title_id = 0x{0:X}", titleId);
                using (var reader = client.Execute())
                {
                    if (reader.HasRows)
                    {
                        while (reader.Read())
                        {
                            var ep = new NetworkAuthorizationListItem
                            {
                                protocol = GetProtocolId((String)reader["vc_protocol"]),
                                port = (ushort)(int)reader["i_port"],
                                fromIP = (uint)(int)reader["i_from_ip"],
                                toIP = (uint)(int)reader["i_to_ip"],
                                server = (String)reader["vc_hostname"],
                                path = (String)reader["vc_path"],
                                appliesTo = WSClient.GetNullableString(reader, "vc_applies_to_uri"),
                            };

                            ep.serverLen = (ushort)(ep.server != null ? ep.server.Length : 0);
                            ep.pathLen = (ushort)(ep.path != null ? ep.path.Length : 0);
                            ep.appliesToLen = (ushort)(ep.appliesTo!= null ? ep.appliesTo.Length : 0);

                            endpoints.Add(ep);
                        }
                    }
                }
            }

            return endpoints;
        }

        public static UInt16 GetProtocolId(String protocol)
        {
            switch (protocol.ToLower())
            {
                case "http":
                    return 1;
                case "https":
                    return 2;
                default:
                    return 3;
            }
        }

        public static void ClearBusinessPartners()
        {
            ClearBusinessPartners("TestBusinessPartner");
        }

        public static void ClearBusinessPartners(String businessPartnerPrefix)
        {
            String sql = String.Format(@"
                declare @bp_prefix varchar(100) = '{0}%'

                -- Delete all the endpoints
                delete from t_sts_title_endpoint where vc_applies_to_uri in (
	                select vc_applies_to_uri from t_sts_applies_to at
		                inner join t_sts_business_partner bp on at.uid_business_partner_id = bp.uid_business_partner_id
		                where bp.vc_friendly_name like @bp_prefix
	                )

                -- Delete all the applies to claim mappings
                delete from t_sts_applies_to_claim
	                where vc_claim_uri like '%/NetworkAuthTestClaim'
                	
                -- Delete all the applies to values
                delete from t_sts_applies_to 
	                where uid_business_partner_id in (
		                select uid_business_partner_id from t_sts_business_partner
		                where vc_friendly_name like @bp_prefix
	                )

                -- Delete all the claims
                delete from t_sts_claim
	                where vc_friendly_title like 'NetworkAuthTestClaim%'

                -- Delete all the business partner title mappings
                delete from t_sts_business_partner_title
	                where uid_business_partner_id in (
		                select uid_business_partner_id from t_sts_business_partner
		                where vc_friendly_name like @bp_prefix
	                )

                -- Delete all the business partner title mappings
                delete from t_sts_business_partner_connection_info
	                where uid_business_partner_id in (
		                select uid_business_partner_id from t_sts_business_partner
		                where vc_friendly_name like @bp_prefix
	                )
                	
                -- Delete all the business partners
                delete from t_sts_business_partner
	                where vc_friendly_name like @bp_prefix
            ", businessPartnerPrefix);

            try
            {
                using (var client = SecDB)
                {
                    client.CommandSql = sql;
                    client.ExecuteNonQuery();
                }
            }
            catch(SqlException se)
            {
                Global.RO.Warn("There was a problem trying to clean up test data");
                Global.RO.Warn(se.ToString());
            }
        }

        internal static void ClearEndpoints(IEnumerable<NetworkAuthorizationListItem> endpoints)
        {
            if (endpoints.Count() == 0)
            {
                return;
            }

            // Throw all the deletes into a single command and perform them all at the same time
            StringBuilder sql = new StringBuilder();

            // Remove all the endpoints
            foreach (var endpoint in endpoints)
            {
                sql.AppendFormat("delete from t_applies_to where i_protocol = {0} and vc_server = '{1}' and vc_path = '{2}' and i_protocol = '{3}';", 
                    endpoint.protocol, endpoint.server, endpoint.path, endpoint.port);
            }

            // Now remove all of the associated applies tos
            foreach (var appliesTo in endpoints.Select(e => e.appliesTo).Distinct())
            {
                sql.AppendFormat("delete from t_applies_to where vc_applies_to = '{0}';", appliesTo);
            }

            Npdb.ExecuteScalar(sql.ToString());
        }

        public static void ReloadNetworkAuthorizationList()
        {
            foreach (var resp in ManagementConsole.ExecuteOnAll(Interface.liveinfo, "e :liveinfo reloadnacl"))
            {
                // If the component isn't loaded yet, we'll get some benign failures we can ignore
                if ((!resp.Result && !resp.Response.Contains("Process/Component not found")) || 
                    resp.Response.Contains("Error reloading network authorization list"))
                {
                    throw new UnexpectedTestResultException("Failed to reload network authorization list on LiveInfo at " + resp.EndPoint);
                }
            }
        }
    }

    public class NetworkAuthHelper : IDisposable
    {
        private Boolean isDisposed = false;
        public Boolean IsDisposed { get { return isDisposed; } }

        public Boolean DumpLists { get; set; }

        public XRLGetNetworkAuthorizationList Xrl { get; set; }
        public List<NetworkAuthorizationListItem> Endpoints { get; set; }

        public UInt32 TitleId { get { return Xrl.TitleId; } set { Xrl.TitleId = value; } }

        public static NetworkAuthHelper FromTitleId(UInt32 titleId)
        {
            NetworkAuthHelper helper = new NetworkAuthHelper(titleId);
            helper.Endpoints = NetworkAuth.ReadEndpoints(titleId);

            return helper;
        }

        public NetworkAuthHelper()
        {
            Xrl = new XRLGetNetworkAuthorizationList();
        }

        public NetworkAuthHelper(UInt32 titleId)
        {
            Xrl = new XRLGetNetworkAuthorizationList(titleId);
        }

        public void Execute()
        {
            Execute(HResult.S_OK);
        }

        public void Execute(Boolean verifyResponse)
        {
            Execute(HResult.S_OK, verifyResponse);
        }

        public void Execute(HResult expectedResult)
        {
            Execute(expectedResult, true);
        }

        public void Execute(HResult expectedResult, Boolean verifyResponse)
        {
            if (!Xrl.Execute())
            {
                // If we expect success
                if (expectedResult == HResult.S_OK)
                {
                    throw new UnexpectedTestResultException("GetNetworkAuthorizationList request failed: " + Xrl.GetDumpString());
                }

                // If we expect failure, validate it has the correct result code
                ValueCheck.TestHR("GetNetworkAuthorizationList XErr", expectedResult, Xrl.XErr);
            }
            else
            {
                if (expectedResult != HResult.S_OK)
                {
                    throw new UnexpectedTestResultException("GetNetworkAuthorizationList request succeded unexpectedly");
                }

                this.Endpoints.Sort(NetworkAuthExtensions.Compare);

                if (verifyResponse)
                {
                    try
                    {
                        VerifyResponse(Xrl.Response);
                    }
                    catch
                    {
                        if (DumpLists)
                        {
                            Global.RO.Debug("Expected List");
                            DumpNacl(this.Endpoints);
                            Global.RO.Debug("Actual List");
                            DumpNacl(this.Xrl.Response.authorizationList);
                        }
                        throw;
                    }
                }
            }
        }

        private void DumpNacl(IEnumerable<NetworkAuthorizationListItem> networkAuthorizationList)
        {
            foreach (var i in networkAuthorizationList)
            {
                Global.RO.Debug(i.GetDumpString());
            }
        }

        public void VerifyResponse(GetNetworkAuthorizationListResponse response)
        {
            //DateTime expectedValidUntil = DateTime.UtcNow; // + validUntilTime
            //ValueCheck.Test("ValidUntil", expectedValidUntil, response.expiresOn);

            ValueCheck.Test("AuthorizationListCount", Endpoints.Count, response.authorizationListCount);
            ValueCheck.Test("AuthorizationListLength", Endpoints.Count, response.authorizationList.Length);

            // Duplicate the endponits list
            var expectedEndpoints = Endpoints.ToList();

            for (int i = 0; i < Endpoints.Count; i++)
            {
                var expectedEndpoint = expectedEndpoints[i];
                var actualEndpoint = response.authorizationList[i];

                if (!NetworkAuthExtensions.Equals(expectedEndpoint, actualEndpoint))
                {
                    if (expectedEndpoint.serverLen == actualEndpoint.serverLen && expectedEndpoint.serverLen != 0)
                    {
                        // These are functionally identical, so we can ignore this
                    }
                    else
                    {
                        throw new UnexpectedTestResultException(
                            String.Format("Response contained an unexpected endpoint {0}:{1} [{2}] at position {3}",
                                actualEndpoint.GetServerString(),
                                actualEndpoint.port,
                                actualEndpoint.appliesTo,
                                i));
                    }
                }
            }

            /*
            for (int i = 0; i < Endpoints.Count; i++)
            {
                NetworkAuthorizationListItem actualEndpoint = response.authorizationList[i];
                Boolean found = false;

                for (int j = 0; j < expectedEndpoints.Count; j++)
                {
                    NetworkAuthorizationListItem expectedEndpoint = expectedEndpoints[j];
                    if (NetworkAuthExtensions.Equals(expectedEndpoint,actualEndpoint))
                    {
                        expectedEndpoints.Remove(expectedEndpoint);
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    throw new UnexpectedTestResultException(
                        String.Format("Response contained an unexpected endpoint {0}:{1} [{1}]",
                            actualEndpoint.GetServerString(),
                            actualEndpoint.port,
                            actualEndpoint.appliesTo));
                }
            }

            if (expectedEndpoints.Count > 0)
            {
                throw new UnexpectedTestResultException(String.Format("Response missing {0} expected endpoint(s).", expectedEndpoints.Count));
            }
            */
        }

        public void GenerateEndpoints(UInt32 endpointCount)
        {
            this.Endpoints = NetworkAuth.GenerateEndpoints(this.TitleId, endpointCount, 1);
        }

        public void GenerateEndpoints(UInt32 endpointCount, UInt32 businessPartnerCount)
        {
            this.Endpoints = NetworkAuth.GenerateEndpoints(this.TitleId, endpointCount, businessPartnerCount);
        }

        public void AddEndpoint(NetworkAuthorizationListItem endpoint)
        {
            AddEndpoint(endpoint, true);
        }

        public void AddEndpoint(NetworkAuthorizationListItem endpoint, Boolean propEndpoint)
        {
            if (propEndpoint)
            {
                NetworkAuth.PropEndpoint(this.TitleId, endpoint);
            }

            if (this.Endpoints == null)
            {
                this.Endpoints = new List<NetworkAuthorizationListItem>();
            }

            this.Endpoints.Add(endpoint);
        }

        public void Dispose()
        {
            Dispose(true);   
        }

        protected void Dispose(Boolean disposing)
        {
            if (!isDisposed)
            {
                isDisposed = true;

                if (disposing)
                {
                    NetworkAuth.ClearBusinessPartners();
                    //NetworkAuth.ClearEndpoints(this.Endpoints);
                    //NetworkAuth.ClearReliantParties(this.ReliantParties.Select(p => p.reliantpartyid));
                }
            }
        }
    }

    public static class NetworkAuthExtensions
    {
        public static void Verify(this NetworkAuthorizationListItem endpoint, NetworkAuthorizationListItem otherEndpoint)
        {
            ValueCheck.Test("protocol", endpoint.protocol, otherEndpoint.protocol);
            ValueCheck.Test("port", endpoint.port, otherEndpoint.port);
            ValueCheck.Test("serverLen", endpoint.serverLen, otherEndpoint.serverLen);
            ValueCheck.Test("server", endpoint.server, otherEndpoint.server);
            ValueCheck.Test("fromIP", endpoint.fromIP, otherEndpoint.fromIP);
            ValueCheck.Test("toIP", endpoint.toIP, otherEndpoint.toIP);
            ValueCheck.Test("pathLen", endpoint.pathLen, otherEndpoint.pathLen);
            ValueCheck.Test("path", endpoint.path, otherEndpoint.path);
            ValueCheck.Test("appliesToLen", endpoint.appliesToLen, otherEndpoint.appliesToLen);
            ValueCheck.Test("appliesTo", endpoint.appliesTo, otherEndpoint.appliesTo);
        }

        public static Boolean Equals(this NetworkAuthorizationListItem endpoint, NetworkAuthorizationListItem otherEndpoint)
        {
            return endpoint.protocol == otherEndpoint.protocol &&
                   endpoint.port == otherEndpoint.port &&
                   endpoint.serverLen == otherEndpoint.serverLen &&
                   endpoint.server == otherEndpoint.server &&
                   // It doesn't matter which ip we reverse, we just have to reverse one of them
                   endpoint.fromIP == ReverseIPAddress(otherEndpoint.fromIP) && 
                   endpoint.toIP == ReverseIPAddress(otherEndpoint.toIP) &&
                   endpoint.pathLen == otherEndpoint.pathLen &&
                   endpoint.path == otherEndpoint.path &&
                   endpoint.appliesToLen == otherEndpoint.appliesToLen &&
                   // If the length is zero, then we don't check the appliesTo to deal with nulls
                   (endpoint.appliesToLen == 0 || endpoint.appliesTo == otherEndpoint.appliesTo);
        }

        public static Int32 Compare(this NetworkAuthorizationListItem a, NetworkAuthorizationListItem b)
        {
            Int32 compRes = 0;

            // First see if we've got an empty server name
            if (a.serverLen == 0 || b.serverLen == 0)
            {
                // If they are both empty
                if (a.serverLen == b.serverLen)
                {
                    // Then we can sort by the ip addresses
                    if ((compRes = a.fromIP.CompareTo(b.fromIP)) != 0)
                    {
                        return compRes;
                    }
                    else if ((compRes = a.toIP.CompareTo(b.toIP)) != 0)
                    {
                        return compRes;
                    }

                    // If the ip's are the same, then continue with the rest of the comparisons
                }
                else
                {
                    // One of them is empty, that means it has an IP.
                    // Return it before the one with a server name
                    return -b.serverLen.CompareTo(a.serverLen);
                }
            }
            // Otherwise do a real server name sort
            else
            {
                String aBld = a.server.Substring(0, a.server.IndexOf('.'));
                String bBld = b.server.Substring(0, b.server.IndexOf('.'));

                if (aBld == "*" || bBld == "*")
                {
                    if (aBld == bBld)
                    {
                        //if ((compRes = a.server.CompareTo(b.server)) != 0)
                        if ((compRes = a.serverLen.CompareTo(b.serverLen)) != 0)
                        {
                            return -compRes;
                        }
                    }
                    else
                    {
                        return aBld == "*" ? 1 : -1;
                    }
                }
            }

            // If host/ips are equivalent, compare the port
            if ((compRes = a.port.CompareTo(b.port)) != 0)
            {
                return compRes;
            }

            // If ports are the same, check protocol
            if ((compRes = a.protocol.CompareTo(b.protocol)) != 0)
            {
                return compRes;
            }

            // Same host, port, protocol.  Check the path
            if ((compRes = a.path.CompareTo(b.path)) != 0)
            {
                return compRes;
            }

            // They are identical
            return 0;
        }

        public static String GetServerString(this NetworkAuthorizationListItem endpoint)
        {
            String server = null;

            if (!String.IsNullOrEmpty(endpoint.server))
            {
                server = endpoint.server;
            }
            else
            {
                IPAddress from = new IPAddress(endpoint.fromIP);
                IPAddress to = new IPAddress(endpoint.toIP);

                if (from == to)
                {
                    server = from.ToString();
                }
                else
                {
                    server = from + "-" + to;
                }
            }

            return server;
        }

        public static String GetProtocolString(this NetworkAuthorizationListItem endpoint)
        {
            switch(endpoint.protocol)
            {
                case 1:
                    return "http";
                case 2:
                    return "https";
                default:
                    return "Unknown";
            }
        }

        public static String GetUrl(this NetworkAuthorizationListItem endpoint)
        {
            return String.Format("{0}://{1}:{2}{3}", endpoint.GetProtocolString(), endpoint.GetServerString(), endpoint.port, endpoint.path);
        }

        public static String GetDumpString(this NetworkAuthorizationListItem endpoint)
        {
            return String.Format("{0}://{1}:{2}{3} [{4}]", 
                endpoint.GetProtocolString(), 
                endpoint.GetServerString(), 
                endpoint.port, 
                endpoint.path, 
                endpoint.appliesToLen > 0 ? endpoint.appliesTo.ToString() : "<null>");
        }

        public static UInt32 ReverseIPAddress(UInt32 ipAddress)
        {
            return (UInt32)(((ipAddress & 0x000000FF) << 24) | 
                            ((ipAddress & 0x0000FF00) <<  8) | 
                            ((ipAddress & 0x00FF0000) >>  8) | 
                            ((ipAddress & 0xFF000000) >> 24));
        }
    }
}