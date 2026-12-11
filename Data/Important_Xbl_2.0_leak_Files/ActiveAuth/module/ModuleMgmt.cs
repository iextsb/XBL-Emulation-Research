// 
// ModuleMgmt.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Module
// Xbox Online Service
//
// Provides XMGMT command handling, output wrappers, etc.
//
// Author: kgoodier 6/2007
//

using System;

using xonline.common.config;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.log)]
[assembly: XomAreaDefinition(XomAreaName.aamodule)]

namespace xonline.server.activeauth.module
{
    // -----------------------------------------------------------------------------------
    // ModuleXomCallback class - XMgmt callback handler class
    // -----------------------------------------------------------------------------------
    public class ModuleXomCallback
    {
        private const string c_HelpText = @"
Active Auth Module help:
  reload         : Reloads the list of policies from the database
  listpolicies   : List currently loaded policies
  listclients    : List currently tracked client records when anti-dos tracking is on
  listips        : List currently configured ip overrides
  healthcheck    : Returns information about the state of the module
";

        // -------------------------------------------------------------------------------
        // OnControlRequest - called by XMgmt when a control request is sent
        // -------------------------------------------------------------------------------
        public static void OnControlRequest( object sender, ControlRequestEventArgs args )
        {
            string str = null;
            try
            {
                switch(args.Command)
                {

                case "help":
                    str = c_HelpText;
                    break;

                case "reload":
                    if (ActiveAuthModule.PolicyMgr == null)
                    {
                        str = "PolicyMgr has not been initialized. Please report.";
                    }
                    else
                    {
                        str = ActiveAuthModule.ReloadPartners();
                        int count = ActiveAuthModule.PolicyMgr.Reload();
                        str += String.Format("Reloaded {0} policies.", count);
                    }
                    break;

                case "listpolicies":
                    if (ActiveAuthModule.PolicyMgr == null)
                    {
                        str = "PolicyMgr has not been initialized. Please report.";
                    }
                    else
                    {
                        string command = (0 < args.CommandArgs.Length) ? args.CommandArgs[0] : null;
                        str = ActiveAuthModule.PolicyMgr.ListPolicies(command);
                    }
                    break;

                case "listclients":
                    if (ActiveAuthModule.ReqTracker == null)
                    {
                        str = "RequestTracker has not been initialized. Please report.";
                    }
                    else
                    {
                        str = ActiveAuthModule.ReqTracker.GetReportAllClients();
                    }
                    break;

                case "listips":
                    if (ActiveAuthModule.IpRanges == null)
                    {
                        str = "IpRanges has not been intialized. Please report.";
                    }
                    else
                    {
                        str = ActiveAuthModule.IpRanges.ToString();
                    }
                    break;

                case "healthcheck":
                    str = ActiveAuthModule.HealthCheck();
                    break;

                }
            }
            catch(Exception e)
            {
                str = "Error: " + e.ToString();
            }

            if (str != null)
            {
                XomControlConnection.SendMessage( str + "\r\n\r\n", args.RequestId );
                args.Handled = true;
            }
        }
    } 


    // -------------------------------------------------------------------------------
    // Trace class - handy wrappers for making tracing prettier and easier
    //
    // Bloody XomTrace macro means I have to copy & paste this class to use different 
    // tracing areas.
    // -------------------------------------------------------------------------------
    internal static class Trace
    {
        internal static void Low(string format, params object[] args)
        {
            Xom.Trace(XomAreaName.aamodule, LogLevel.L_LOW, Timestamp + format, args);
        }

        internal static void Normal(string format, params object[] args)
        {
            Xom.Trace(XomAreaName.aamodule, LogLevel.L_NORMAL, Timestamp + format, args);
        }

        internal static void High(string format, params object[] args)
        {
            Xom.Trace(XomAreaName.aamodule, LogLevel.L_HIGH, Timestamp + format, args);
        }

        internal static void Error(string format, params object[] args)
        {
            Xom.Trace(XomAreaName.aamodule, LogLevel.L_ERROR, Timestamp + format, args);
        }

        private static string Timestamp
        {
            get 
            {
                DateTime dt = DateTime.Now;
                return dt.ToString(@"hh:mm:ss.fff ");
            }
        }


    }



} 

