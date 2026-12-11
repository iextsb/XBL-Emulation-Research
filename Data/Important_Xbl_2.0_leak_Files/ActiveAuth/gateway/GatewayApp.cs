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
using System.Web.Configuration;

using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.mgmt;
using xonline.common.config;
using xonline.common.installer;

using xonline.server.activeauth.common;

[assembly: XomInstaller( Interface.authsg, typeof(xonline.common.installer.XomAuthSGConfigurator) )]
[assembly: XomInstaller( Interface.authsg_int, typeof(xonline.common.installer.XomAuthSGConfigurator) )]
[assembly: XomInstaller( Interface.authsg_ssl, typeof(xonline.server.activeauth.gateway.XomAuthSGInstancedConfigurator) )]
[assembly: ConfigAttribute(Component.authsg)]

namespace xonline.server.activeauth.gateway
{

// -----------------------------------------------------------------------------
// GatewayApp class - the main application class
// -----------------------------------------------------------------------------
public class GatewayApp : FrontEndApp
{
    public GatewayApp()
        : base(false)  // we'll do our own per-api counters
    {
    }

    // -------------------------------------------------------------------------
    // Application_Start - called once when the front door starts up
    // -------------------------------------------------------------------------
    protected override void OnApplicationStart()
    {
        Trace.High("------------------------------------------------------------------------");
        Trace.High("AuthSG Application_Start");
        Trace.High("------------------------------------------------------------------------");
        
        // Our events should not retrieve SGInfo, ever.
        EventBuilder.ShowSGInfo = false;

        // Tell XMgmt that we want our handler called for control requests
        XomControl.ControlRequestEvent +=
            new XomControl.ControlRequestEventHandler(
                GatewayXomCallback.OnControlRequest
                );

        // Grab settings

        HttpRuntimeSection runtimeSection = (HttpRuntimeSection) 
            WebConfigurationManager.GetSection("system.web/httpRuntime");

        if (runtimeSection != null) {
            _GatewayMaximumRequestLength = runtimeSection.MaxRequestLength * 1024;
        }

        _GatewayTimeoutMilliseconds = GetIntSettingWithDefault(Setting.authsg_gatewayTimeoutSeconds, 60) * 1000;
        Trace.High("StaticInit: GatewayTimeoutMilliseconds is now {0}", _GatewayTimeoutMilliseconds);

        _RequestTimeoutMilliseconds = GetIntSettingWithDefault(Setting.authsg_requestTimeoutSeconds, 60) * 1000;
        Trace.High("StaticInit: RequestTimeoutMilliseconds is now {0}", _RequestTimeoutMilliseconds);

        // Service forwarding table
        Trace.High("Initializing forwarding service table");
        InitializeServiceTable();

        // Register for setting changes
        Config.SettingChange += new SettingChangeEventHandler(OnSettingChange);
        Config.XrlMappingsChange += new XrlMappingsChangeEventHandler(OnXrlMappingsChange);
        Config.VirtualInterfaceChange += new VirtualInterfaceChangeEventHandler(OnVirtualInterfaceChange);

        //Load up the policies from the active auth policies table
        //so that we can look up headers ingoing/outgoing by policy
        Trace.High("Initializing policy data");
        InitializePolicyData();

        Xom.NtEvent( XEvent.Id.AAGW_CONFIG_INFO,
            "Successfully initialized ActiveAuth gateway."
        );

        // Spam
        Trace.Normal( "Active auth gateway started" );
    }

    // -------------------------------------------------------------------------
    // Application_BeginRequest - called at the beginning of every request
    // -------------------------------------------------------------------------
    public override void Application_BeginRequest( object sender, EventArgs e )
    {
        // Call the base class
        base.Application_BeginRequest( sender, e );

        // Perfcounters
        GatewayGlobalCounters.Counters.RequestsInProgress.Increment();

        Trace.Normal("BeginRequest({0})", HttpContext.Current.Request.RawUrl);
    }

    // -------------------------------------------------------------------------
    // Application_EndRequest - called at the end of every request
    // -------------------------------------------------------------------------
    public override void Application_EndRequest( object sender, EventArgs e )
    {
        // Perf counters
        GatewayGlobalCounters.Counters.RequestsInProgress.Decrement();
        GatewayGlobalCounters.Counters.TotalRequests.Increment();
        GatewayGlobalCounters.Counters.RequestsPerSec.Increment();

        GatewayGlobalCounters.Counters.AverageExecutionTimeBase.Increment();
        GatewayGlobalCounters.Counters.AverageExecutionTime.IncrementBy(
            TimeElapsed
            );

        // Call the base class
        base.Application_EndRequest(sender, e);

        Trace.Normal("EndRequest({0}), {1} ms",
            HttpContext.Current.Request.RawUrl,
            MillisecondsElapsed.ToString()
        );
    }

    public static Dictionary<string, ServiceNode> Services
    {
        get
        {
            return _Services;
        }
    }

    public static PolicyManager GatewayPolicyManager
    {
        get
        {
            return _PolicyMgr;
        }
    }

    internal static bool TryLookupRoutingPolicy(ApiPolicy policy, string url, out IRouteInfo foundRoute)
    {
        if (string.IsNullOrEmpty(policy.HostNameMapping))
        {
            ServiceNode service;

            if (TryLookupService(url, out service))
            {
                foundRoute = service as IRouteInfo;
                return true;
            }
        }
        else
        {
            foundRoute = new ApiPolicyRouteInfo(policy);
            return true;
        }

        foundRoute = null;
        return false;
    }

    // -------------------------------------------------------------------------
    // Looks up a service for a url
    // -------------------------------------------------------------------------
    public static bool TryLookupService(string url, out ServiceNode foundService)
    {
        string urlLower = url.ToLower(); //Currently there is only one caller that already does this.  Leaving this here to protect against future changes.

        // Look for an exact match
        if (Services.TryGetValue(urlLower, out foundService))
        {
            return true;
        }

        // Look for a partial match
        List<KeyValuePair<string, ServiceNode>> partialMatchServices = _ServicesForPartialMatch; //use a local reference in case partialMatchServices is changed during the call

        foreach (KeyValuePair<string, ServiceNode> service in partialMatchServices)
        {
            if (urlLower.StartsWith(service.Key))
            {
                foundService = service.Value;
                return true;
            }
        }

        foundService = null;
        return false;
    }

    // -------------------------------------------------------------------------
    // Reload - performs a dynamic reload of this app. Expected to be called by an xmgmt 
    // command.
    // -------------------------------------------------------------------------
    public static void Reload()
    {
        Trace.Normal("Reinitialize Begin");
        InitializeServiceTable();
        Trace.Normal("Reinitialize Complete");

        Trace.Normal("Reinitialize Policy Manager");
        InitializePolicyData();
        Trace.Normal("Reinitialize Policy Manager Complete");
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

        List<KeyValuePair<string, ServiceNode>> servicesForPartialMatch;

        // Call the protected function that will find in the service table
        LoadForwardingServiceTable(services);

        servicesForPartialMatch = BuildPartialServiceMatchTable(services);

        // Swap in the new settings
        _Services                = services;
        _ServicesForPartialMatch = servicesForPartialMatch;
    }

    // -------------------------------------------------------------------------
    // Builds the list of XRLs that allow for partial name matches.
    // -------------------------------------------------------------------------
    private static List<KeyValuePair<string, ServiceNode>> BuildPartialServiceMatchTable(Dictionary<string, ServiceNode> services)
    {
        List<KeyValuePair<string, ServiceNode>> servicesForPartialMatch = new List<KeyValuePair<string, ServiceNode>>();

        foreach (KeyValuePair<string, ServiceNode> service in services)
        {
            if (service.Value._allowNoExactMatch)
            {
                servicesForPartialMatch.Add(service); //note that the key in services already been ToLowered() in LoadForwardingServiceTable, so we can re-use the pair as-is.
            }
        }

        return servicesForPartialMatch;
    }

    // ------------------------------------------------------------------------
    // LoadForwardingServiceTable - gets list of services (proxy destinations) from the 
    // npdb, specifically the t_xrl_get_virtual_interface_mappings table where the 
    // ti_authsg column is true.
    // ------------------------------------------------------------------------
    private   static void LoadForwardingServiceTable(
        Dictionary<string, ServiceNode> Services
        )
    {
        SqlConnection  npdbCnt;

        Trace.Normal("LFST - Start");
        using (npdbCnt = new SqlConnection(Config.NpdbConnectionString))
        {
            npdbCnt.Open();

            SqlCommand sqlCmd = new SqlCommand(
                "p_authsg_get_forward_service_list",
                npdbCnt
                );
            sqlCmd.CommandType = CommandType.StoredProcedure;

            using (SqlDataReader sqlReader = sqlCmd.ExecuteReader())
            {
                int row = 0;

                while (sqlReader.Read())
                {
                    int i;

                    //
                    // Check for nulls
                    //
                    for (i = 0; i < 6; ++i)
                    {
                        if (sqlReader.IsDBNull(i))
                        {
                            throw new Exception(
                                "Row " +
                                row.ToString() +
                                " Element " +
                                i.ToString() +
                                " is null."
                                );
                        }
                    }

                    // Create a new service node
                    ServiceNode newService = new ServiceNode();

                    // Get the XRL
                    string xrl = "";
                    xrl = sqlReader.GetString(0).ToLower();

                    try
                    {
                        string strVirtualInterface = sqlReader.GetString(1);

                        // Convert the virtual interface string to an enum value
                        newService._viface = strVirtualInterface;

                        // Fill in the Site ID
                        newService._siteid = sqlReader.GetInt32(2);

                        // Fill in the Max URL length
                        newService._maxUrlLength = sqlReader.GetInt32(3);

                        // Fill in the Max Content Length
                        newService._maxContentLength = sqlReader.GetInt32(4);

                        // Fill in the max Query String Length
                        newService._maxQueryStringLength = sqlReader.GetInt32(5);

                        // Fill in the allow no exact match option
                        newService._allowNoExactMatch = (0 != sqlReader.GetByte(6));

                    } catch (ArgumentException e)
                    {
                        throw new Exception(
                            "Virtual Interface element '" +
                            sqlReader.GetString(1) +
                            "' is not a valid virtual interface name.",
                            e);
                    }

                    // Place the service in the hash table
                    Services[ xrl ] = newService;
                    Trace.Low(
                        "Service[{0}] = [{1},{2},{3},{4},{5},{6}]",
                        xrl,
                        newService._siteid,
                        newService._viface,
                        newService._maxUrlLength,
                        newService._maxContentLength,
                        newService._maxQueryStringLength,
                        newService._allowNoExactMatch
                        );

                    // Next row
                    row++;
                }

            }

            npdbCnt.Close();
        }
        Trace.Normal("LFST - End");

    }


    // ------------------------------------------------------------------------
    // ListServices - xmgmt command handler, lists all configured services (proxy 
    // destinations).
    // ------------------------------------------------------------------------
    public static string ListServices( )
    {
        StringBuilder                   sb       = new StringBuilder();
        Dictionary<string, ServiceNode> services = null;

        // Local copy of store to prevent exchanges from underneath us
        services = GatewayApp.Services;

        if (services == null)
        {
            sb.AppendFormat("No Services Found.\r\n");
            return sb.ToString();
        }

        foreach (KeyValuePair<string, ServiceNode> kvp in services)
        {
            ServiceNode service = (ServiceNode) kvp.Value;

            // Grab the virtual interface
            IVirtualInterfaceInfo serviceVInterface = Config.GetVirtualInterface(
                service._viface,
                service._siteid
                );

            sb.AppendFormat(
                "{0}\r\n" +
                "    Site Id:    {2,-8} Interface:  {1}\r\n" +
                "    Max URL:    {5,-8} Max Query:  {6,-8} Max Content: {7,-8}  Exact Match:{8}\r\n" +
                "    IP Address: {3}:{4}\r\n\r\n",
                kvp.Key,
                service._viface,
                service._siteid,
                serviceVInterface.IPAddressString,
                serviceVInterface.Port.ToString(),
                service._maxUrlLength,
                service._maxQueryStringLength,
                service._maxContentLength,
                !service._allowNoExactMatch
                );

        }
        sb.AppendFormat("Number of services: {0}\r\n", services.Count);
        return sb.ToString();
    }

    // -------------------------------------------------------------------------
    // OnSettingChange - handles changes to npdb settings
    // -------------------------------------------------------------------------
    public static void OnSettingChange(object sender, SettingChangeEventArgs eventArgs)
    {
        int value;

        try
        {
            switch (eventArgs.Setting)
            {
                case Setting.authsg_gatewayTimeoutSeconds:
                    if (Int32.TryParse(eventArgs.ValueNew, out value))
                    {
                        _GatewayTimeoutMilliseconds = value * 1000;
                        Trace.High("OnSettingChange: GatewayTimeoutMilliseconds is now {0}", _GatewayTimeoutMilliseconds);
                        return;
                    }

                    break;

                case Setting.authsg_requestTimeoutSeconds:
                    if (Int32.TryParse(eventArgs.ValueNew, out value))
                    {
                        _RequestTimeoutMilliseconds = value * 1000;
                        Trace.High("OnSettingChange: RequestTimeoutMilliseconds is now {0}", _RequestTimeoutMilliseconds);
                        return;
                    }

                    break;
            }
        }
        catch (Exception e)
        {
            throw new XRLException(
                XblException.GetHResult(e), XEvent.Id.AAGW_CONFIG_INVALID_SETTING, e,
                "Error parsing setting {0}, value = '{1}'", eventArgs.Setting, eventArgs.ValueNew
            );
        }
    }

    // -------------------------------------------------------------------------
    // OnXrlMappingsChange - handles changes to t_xrl_virtual_interface_mappings
    // -------------------------------------------------------------------------
    public static void OnXrlMappingsChange(object sender, EventArgs eventArgs)
    {
        // No info in the event args, so reload everything.
        Trace.High("OnXrlMappingsChange: Initializing forwarding service table");
        InitializeServiceTable();
    }

    // -------------------------------------------------------------------------
    // OnVirtualInterfaceChange - handles changes to virtual interface in NPDB
    // -------------------------------------------------------------------------
    public static void OnVirtualInterfaceChange(object sender, EventArgs eventArgs)
    {
        // We don't need to do anything here.  We are only handling this
        // event because if we don't we do not get the changes
    }

    // -------------------------------------------------------------------------
    // GetIntSettingWithDefault - parses an npdb setting into an int, using a default 
    // value if something goes wrong (also logs an event).
    // -------------------------------------------------------------------------
    public static int GetIntSettingWithDefault(string setting, int defaultVal)
    {
        int val;
        string strVal = Config.GetSetting(setting); 
        if (!Int32.TryParse(strVal, out val))
        {
            Xom.NtEvent(XEvent.Id.AAGW_CONFIG_INVALID_SETTING, 
                "Error parsing setting {0} ({1})",
                setting, strVal
            );

            val = defaultVal;
        }
        return val;
    }

    public static int InitializePolicyData()
    {
        if (_PolicyMgr == null)
        {
            _PolicyMgr = new PolicyManager();
        }

        int count = 0;

        try
        {
            count = _PolicyMgr.Reload();
        }
        catch(Exception)
            {
                Xom.NtEvent(XEvent.Id.AAGW_CONFIG_INVALID_SETTING, "Unable to load activeauth policies"); 
            }

        return count;
    }

    public static int RequestTimeoutMilliseconds {
        get { return _RequestTimeoutMilliseconds; }
    }

    public static int GatewayTimeoutMilliseconds {
        get { return _GatewayTimeoutMilliseconds; }
    }

    public static int GatewayMaximumRequestLength
    {
        get { return _GatewayMaximumRequestLength; }
    }

    // -------------------------------------------------------------------------
    // Private Static Members
    // -------------------------------------------------------------------------
    private static volatile Dictionary<string, ServiceNode>         _Services = null;
    private static volatile List<KeyValuePair<string, ServiceNode>> _ServicesForPartialMatch = null;
    private static volatile PolicyManager                           _PolicyMgr = null;

    // these values are immediately overwritten in application start.
    private static volatile int _RequestTimeoutMilliseconds  = 60000;
    private static volatile int _GatewayTimeoutMilliseconds  = 60000;
    private static volatile int _GatewayMaximumRequestLength = 4 * 1024 * 1024;
}

public interface IRouteInfo
{
    bool IsXRLMapping { get; }

    int MaxUrlLength { get; }

    int MaxContentLength { get; }

    int MaxQueryStringLength { get; }
}

public class ServiceNode : IRouteInfo
{
    public string           _viface;
    public int              _siteid;
    public int              _maxUrlLength;
    public int              _maxContentLength;
    public int              _maxQueryStringLength;
    public bool             _allowNoExactMatch;

    // IRouteInfo Implementation
    public bool IsXRLMapping { get { return true; } }

    public int MaxUrlLength { get { return _maxUrlLength; } }

    public int MaxContentLength { get { return _maxContentLength; } }

    public int MaxQueryStringLength { get { return _maxQueryStringLength; } }
}

internal class ApiPolicyRouteInfo : IRouteInfo
{
    private ApiPolicy   _apiPolicy = null;

    public ApiPolicyRouteInfo(ApiPolicy p)
    {
        this._apiPolicy = p;
    }

    public bool IsXRLMapping
    {
        get { return false; }
    }

    public int MaxUrlLength
    {
        get { return this._apiPolicy.MaxUrlLength; }
    }

    public int MaxContentLength
    {
        get { return this._apiPolicy.MaxContentLength; }
    }

    public int MaxQueryStringLength
    {
        get { return this._apiPolicy.MaxQueryStringLength; }
    }

    public string HostNameMapping
    {
        get { return this._apiPolicy.HostNameMapping; }
    }
}


// Custom healthcheck to block requests on the external interface.

public class AuthsgHealthcheck : xonline.common.health.BaseHealthRequest
{
    public override void ProcessRequest( HttpContext ctx )
    {

        IInterfaceInfo iinfo;
        iinfo = Config.GetInterface(Interface.authsg_int);
        int reqPort = CallSource.GetPort(ctx); 

        if (reqPort != iinfo.Port)
        {
            // not on the authsg_int interface, block it
            ctx.Response.StatusCode = (int)HttpStatusCode.NotFound; // 404
        }
        else
        {
            // it's ok, let it through
            base.ProcessRequest(ctx);
        }
    }

}



}

