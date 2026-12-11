//
// GatewayApp.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Gateway Service
// Xbox Online Service
//
// Author: kgoodier 6/2007
//

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Web;
using System.Data;
using System.Data.SqlClient;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Net;
using System.Text.RegularExpressions;
using System.Web.Configuration;

namespace xonline.server.activeauth.gateway
{
public class GatewayApp : HttpApplication
{
    //*** Added: Configure machine to forward to here:
    public const string HardcodedMachineToForwardTo = "10.195.98.225";

    public GatewayApp()
    {
        //*** FeApp OnApplicationStart moved to here
        // Grab settings

        HttpRuntimeSection runtimeSection = (HttpRuntimeSection) 
            WebConfigurationManager.GetSection("system.web/httpRuntime");

        if (runtimeSection != null) {
            _GatewayMaximumRequestLength = runtimeSection.MaxRequestLength * 1024;
        }

        // Hostname mappings (alternate form of routing)
        InitializeHostnameMappings(new string[]{});

        // Service forwarding table
        InitializeServiceTable();
    }

    public static Dictionary<string, ServiceNode> Services
    {
        get
        {
            return _Services;
        }
    }

    // -------------------------------------------------------------------------
    // Looks up a service for a url
    // -------------------------------------------------------------------------
    public static bool TryLookupService(string url, out ServiceNode foundService)
    {
        foundService = null;
        return false;
    }

    // -------------------------------------------------------------------------
    // Looks up a new hostname mapping
    // -------------------------------------------------------------------------
    public static bool TryLookupHost(string host, out string newHost)
    {
        newHost = HardcodedMachineToForwardTo; //***replaced with a simple name or ip of the back-end service
        return true;
    }

    // -------------------------------------------------------------------------
    // InitializeServiceTable - loads the global url forwarding service table.
    // -------------------------------------------------------------------------
    public static void InitializeServiceTable()
    {
        Dictionary<string, ServiceNode> services =
            new Dictionary<string, ServiceNode>(
                StringComparer.CurrentCultureIgnoreCase
                );

        List<KeyValuePair<string, ServiceNode>> servicesForPartialMatch = null;

        // Call the protected function that will find in the service table
        //*** REMOVED ***

        // Swap in the new settings
        _Services                = services;
        _ServicesForPartialMatch = servicesForPartialMatch;
    }

    // -------------------------------------------------------------------------
    // InitializeHostnameMappings - given a delimited list of hostnames, split them up 
    // into a dictionary of [hostname, new hostname] pairs.
    // -------------------------------------------------------------------------
    private static void InitializeHostnameMappings(string[] hostnamePairs)
    {
        Dictionary<string, string> hostnameMappings = 
            new Dictionary<string, string>(
                hostnamePairs.Length,
                StringComparer.CurrentCultureIgnoreCase
                );

        //*** REMOVED ***

        // Swap in new hostnames
        _HostnameMappings = hostnameMappings;
    }

    public static int RequestTimeoutMilliseconds {
        get { return _RequestTimeoutMilliseconds; }
    }

    public static int GatewayTimeoutMilliseconds {
        get { return _GatewayTimeoutMilliseconds; }
    }

    public static int GatewayMaximumRequestLength {
        get { return _GatewayMaximumRequestLength; }
    }

    // -------------------------------------------------------------------------
    // Private Static Members
    // -------------------------------------------------------------------------
    private static volatile Dictionary<string, ServiceNode>         _Services = null;
    private static volatile List<KeyValuePair<string, ServiceNode>> _ServicesForPartialMatch = null;
    private static volatile Dictionary<string, string>              _HostnameMappings = null;

    // these values are immediately overwritten in application start.
    private static volatile int _RequestTimeoutMilliseconds  = 60000;
    private static volatile int _GatewayTimeoutMilliseconds  = 60000;
    private static volatile int _GatewayMaximumRequestLength = 4 * 1024 * 1024;
}

public class ServiceNode
{
    public string           _viface;
    public int              _siteid;
    public int              _maxUrlLength;
    public int              _maxContentLength;
    public int              _maxQueryStringLength;
    public bool             _allowNoExactMatch;
}

}

