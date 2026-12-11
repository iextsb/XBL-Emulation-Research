/*
 * Copyright (c) 2008 Microsoft Corporation
 *
 * Xbox Network Authorization List
 *
 * GetNetworkAuthorizationList.cs
 *
 * Implementation of GetNetworkAuthorization request
 *
 */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Caching;
using System.Xml.Serialization;

using Microsoft.Webstore.WstClient;

using xonline.common.config;
using xonline.common.feapp;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.sqlclient;
using xonline.common.health;
using xonline.common.sql.webstore;

using xonline.config.sts.interfaces;
using xonline.config.sts.databaseconfig;

[assembly: XomAreaDefinition(XomAreaName.glcTrace)]

namespace xonline.server.liveinfo.fd
{
    public sealed class GetNetworkAuthorizationList : FrontEndHandler<GetNetworkAuthorizationListRequest, GetNetworkAuthorizationListResponse>
    {
        private const ushort MAX_ENDPOINT_LIST = 200;
        private static bool _bSuccessfulLoad = true;
        private static List<UInt32> _misconfiguredList = new List<UInt32>();
        private static Dictionary<UInt32, GetNetworkAuthorizationListResponse> _responseCache = new Dictionary<UInt32, GetNetworkAuthorizationListResponse>();
        private static Dictionary<UInt32, List<Guid>> _businessPartnerTitles = new Dictionary<uint, List<Guid>>();

        public static bool Reload()
        {
            _misconfiguredList.Clear();
            Dictionary<UInt32, GetNetworkAuthorizationListResponse> newResponseCache = new Dictionary<UInt32, GetNetworkAuthorizationListResponse>();
            Dictionary<UInt32, List<Guid>> newBusinessPartnerTitles = new Dictionary<UInt32, List<Guid>>();

            try
            {
                DatabaseConfigurationProvider provider = new DatabaseConfigurationProvider();
                provider.Load();

                foreach(IIEBBusinessPartner partner in provider.IEBBusinessPartners.Values)
                {
                    foreach(ITitle title in partner.Titles.Values)
                    {
                        try
                        {
                            newResponseCache.Add(title.TitleID, BuildResponse(title));
                            
                            if (!newBusinessPartnerTitles.ContainsKey(title.TitleID))
                            {
                                newBusinessPartnerTitles.Add(title.TitleID, new List<Guid>());
                            }
                            newBusinessPartnerTitles[title.TitleID].Add(partner.Id);
                        }
                        catch(Exception e)
                        {
                            Xom.NtEvent(XEvent.Id.GET_NETWORK_AUTHORIZATION_LIST_CONFIG_ERROR, e,
                                    "Failed to load title {0}.  Check internal exception for details.  Loading will continue.",
                                    title.TitleID.ToString());

                            _misconfiguredList.Add(title.TitleID);
                        }
                    }
                }

                _responseCache = newResponseCache;
                _businessPartnerTitles = newBusinessPartnerTitles;
                _bSuccessfulLoad = true;
            }
            catch(Exception e)
            {
                _bSuccessfulLoad = false;
                Xom.NtEvent(XEvent.Id.GET_NETWORK_AUTHORIZATION_LIST_CONFIG_ERROR, e,
                    "Failed to load database configuration.  Check internal exception for more details.");
            }

            return _bSuccessfulLoad;
        }

        public static bool IsLoadedSuccessfully()
        {
            return _bSuccessfulLoad;
        }

        public static string ListTitle(uint titleId)
        {
            StringBuilder sb = new StringBuilder();
            GetNetworkAuthorizationListResponse resp;

            if (_misconfiguredList.Contains(titleId))
            {
                sb.AppendLine("    This title is in the misconfigured titles list. This means");
                sb.AppendLine("    that it is *not* functional. Look at the event log after a");
                sb.AppendLine("    reload for more details.");
            }
            else
            {
                if (!_responseCache.TryGetValue(titleId, out resp) || resp.authorizationList.Length <= 0)
                {
                    sb.AppendLine("    No matching endpoint configuration.");
                }
                else
                {
                    sb.AppendLine("    AppliesTo|Host|Path|FromIp|ToIp|Port|Protocol");

                    foreach (NetworkAuthorizationListItem item in resp.authorizationList)
                    {
                        sb.AppendFormat(String.Format("    {0}|{1}|{2}|{3}|{4}|{5}|{6}", (item.appliesTo == null) ? "<NULL>" : item.appliesTo, 
                                                        item.server, item.path, item.fromIP, item.toIP, item.port, item.protocol));
                        sb.AppendLine();
                    }
                }

                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine("Business partners configured for this title:");
                if (!_businessPartnerTitles.ContainsKey(titleId) || _businessPartnerTitles[titleId].Count <= 0)
                {
                    sb.AppendLine("    No matching business partner configuration.");
                }
                else
                {
                    foreach (Guid g in _businessPartnerTitles[titleId])
                    {
                        sb.AppendLine("    " + g.ToString());
                    }
                }
            }
         
            return sb.ToString();
        }

        public static List<uint> GetLoadedTitleList()
        {
            return new List<uint>(_responseCache.Keys);
        }

        public static List<uint> GetMisconfiguredTitleList()
        {
            return _misconfiguredList;
        }

        private static GetNetworkAuthorizationListResponse BuildResponse(ITitle title)
        {
            List<NetworkAuthorizationListItem> endpoints = new List<NetworkAuthorizationListItem>();

            if(title.Endpoints.Count > MAX_ENDPOINT_LIST)
            {
                // This is the maximum number of items that can be in there.  Anything more is a config error.
                throw new XRLException(
                    HResult.E_FAIL,
                    XEvent.Id.GET_NETWORK_AUTHORIZATION_LIST_CONFIG_ERROR,
                    "Title ID {0} has too many endpoints.",
                    title.TitleID);
            }
            foreach(IEndpoint endpoint in title.Endpoints)
            {
                NetworkAuthorizationListItem endpointItem = new NetworkAuthorizationListItem();

                endpointItem.port = (ushort)endpoint.Port;
                endpointItem.server = endpoint.Hostname;
                endpointItem.path = endpoint.Path;
                endpointItem.appliesTo = endpoint.AppliesTo != null ? endpoint.AppliesTo.AppliesToUri.ToString() : "";

                //xbox console is expecting the ip to be in 
                //network byte order, so needs to have the byte order reversed
                endpointItem.fromIP = LiveInfoUtil.ReverseBytes(endpoint.FromIP);
                endpointItem.toIP = LiveInfoUtil.ReverseBytes(endpoint.ToIP);
                endpointItem.protocol = endpoint.ProtocolID;

                endpoints.Add(endpointItem);
            }           

            GetNetworkAuthorizationListResponse resp = new GetNetworkAuthorizationListResponse();
            endpoints.Sort(new Comparison<NetworkAuthorizationListItem>(CompareNALIs));
            resp.authorizationList = endpoints.ToArray();

            return resp;
        }

        public override HResult ProcessRequest(HttpContext ctx, GetNetworkAuthorizationListRequest req, out GetNetworkAuthorizationListResponse resp)
        {
            HResult hr = HResult.S_OK;
            resp = null;
            uint titleId = 0;

            try
            {
                titleId = SGInfo.Current.TitleId;

                if(!_responseCache.TryGetValue(titleId, out resp))
                {
                    throw new XRLException(
                            HResult.E_FAIL,
                            XEvent.Id.GET_NETWORK_AUTHORIZATION_LIST_TITLE_NOT_ALLOWED,
                            "Title ID {0} has no network authorization list.  Perhaps a race condition or maligned title.",
                            titleId);
                }
            }
            catch (Exception e)
            {
                hr = HResult.E_FAIL;

                throw new XRLException(
                    HResult.E_FAIL,
                    XEvent.Id.GET_NETWORK_AUTHORIZATION_LIST_ERROR,
                    "Exception running GetNetworkAuthorizationList",
                    e);
            }
            finally
            {
                string[] logParts = new string[] {
                    "GNAL",
                    titleId.ToString(),
                    hr.ToString()
                };

                string logMsg = String.Join("|", logParts);

                Xom.Log(XomAreaName.log, logMsg);
            }

            return hr;
        }

        //See TFS #149104
        //The client does not do any processing on the data it receives. It scans through the
        //received list of endpoints, and selects the first match it finds. This means that a case such as:
        //*.google.com vs youtube.google.com, the wildcard match might win despite being less specific,
        //simply because it was first on the list. This comparison sorts the list according to an agreed set of rules,
        //so that the first match the client will hit is the one we want.
        private static int CompareNALIs(NetworkAuthorizationListItem lhs, NetworkAuthorizationListItem rhs)
        {
            //Handle ip address range entries with no hostname. If both are empty their order doesn't
            //matter. Empty entries get floated to the top since IP is more specific.
            if (String.IsNullOrEmpty(lhs.server) && String.IsNullOrEmpty(rhs.server))
                return 0;
            else if (String.IsNullOrEmpty(lhs.server))
                return -1;
            else if (String.IsNullOrEmpty(rhs.server))
                return 1;

            char lhsTop = lhs.server[0];
            char rhsTop = rhs.server[0];

            if (rhsTop == lhsTop)
            {
                if (lhsTop == '*')
                {
                    int lengthRes = rhs.server.Length.CompareTo(lhs.server.Length);

                    //If we are looking at dual wildcards, make sure the most specific wins.                                
                    //Ex: a.y.z.com can match *.z.com as well as *.y.z.com.                     
                    if (lengthRes != 0)
                    {
                        return lengthRes;
                    }
                }

                //If not wild cards, or equal length, sort according to most specific path.                
                return rhs.path.Length.CompareTo(lhs.path.Length);
            }

            //If we simply have different elements, wildcards lose.
            if (lhsTop == '*')
            {
                return 1;
            }

            if (rhsTop == '*')
            {
                return -1;
            }

            //If neither are wildcards, we don't really care about the order. We still want to return
            //a consistent value to distinguish between different "specific" entries during sorting.
            return rhsTop.CompareTo(lhsTop);
        }
    }
}

