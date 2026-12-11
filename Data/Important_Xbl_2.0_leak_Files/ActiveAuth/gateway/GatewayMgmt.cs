//
// GatewayXomCallback.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Gateway Service
// Xbox Online Service
//
// Author: kgoodier 6/2007
//

using System;

using xonline.common.config;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.authsgtrace)]
[assembly: XomAreaDefinition(XomAreaName.authsglog)]

namespace xonline.server.activeauth.gateway
{
    // -------------------------------------------------------------------------
    // GatewayXomCallback class - XMgmt callback handler class
    // -------------------------------------------------------------------------
    public class GatewayXomCallback
    {
        private const string c_HelpText = @"
Active Auth Gateway help:
  reload    : Reload the mapping tables
  list      : Display the mapping tables
";

        // ---------------------------------------------------------------------
        // OnControlRequest - called by XMgmt when a control request is sent
        // ---------------------------------------------------------------------
        public static void OnControlRequest(
            object                  sender,
            ControlRequestEventArgs args
            )
        {
            string str = null;

            // Debug Tracing
            Trace.Low( "OnControlRequest: Begin {0}", args.Command );

            try
            {
                switch(args.Command)
                {

                case "help":
                    str = c_HelpText;
                    break;

                case "list":
                    str = GatewayApp.ListServices( );
                    break;

                case "reload":
                    GatewayApp.Reload();
                    str = "ActiveAuthGateway reloaded";
                    break;

                case "listpolicies":
                    if(GatewayApp.GatewayPolicyManager == null)
                    {
                        str = "Gateway PolicyManager has not been initialized. Please report.";
                    }
                    else
                    {
                        string command = (0 < args.CommandArgs.Length) ? args.CommandArgs[0] : null;
                        str = GatewayApp.GatewayPolicyManager.ListPolicies(command);
                    }
                    break;

                }
            }
            catch(Exception e)
            {
                XomControlConnection.SendMessage(
                    "Error: " + e.ToString() + "\r\n\r\n",
                    args.RequestId
                    );
            }

            if (str != null)
            {
                XomControlConnection.SendMessage(
                    str + "\r\n\r\n",
                    args.RequestId
                    );
                args.Handled = true;
            }

            // Debug Tracing
            Trace.Low( "OnControlRequest: End {0}", args.Command );

        }

    } // class GatewayXomCallback

    // -------------------------------------------------------------------------
    // Trace class - handy wrappers for making tracing prettier and easier
    // -------------------------------------------------------------------------
    internal static class Trace
    {
        internal static void Low(string format, params object[] args)
        {
            Xom.Trace(
                "authsgtrace",
                LogLevel.L_LOW,
                Timestamp + String.Format(format, args)
                );
        }

        internal static void Normal(string format, params object[] args)
        {
            Xom.Trace(
                "authsgtrace",
                LogLevel.L_NORMAL,
                Timestamp + String.Format(format, args)
                );
        }

        internal static void High(string format, params object[] args)
        {
            Xom.Trace(
                "authsgtrace",
                LogLevel.L_HIGH,
                Timestamp + String.Format(format, args)
                );
        }

        internal static void Error(string format, params object[] args)
        {
            Xom.Trace(
                "authsgtrace",
                LogLevel.L_ERROR,
                Timestamp + String.Format(format, args)
                );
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

