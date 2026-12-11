// 
// MessagingApp.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Messaging Front Door
// Xbox Online Service
// 
// Author: dberke
//
using System;
using System.Web;
using xonline.common.config;
using xonline.common.installer;
using xonline.common.mgmt;
using xonline.common.service;

[assembly: XomSrfInstallerAttribute(Interface.xpnfd_messaging)]
[assembly: XomSrfInstallerAttribute(Interface.xpnfd_messaging_int)]
[assembly: Config(Component.messagingfd)]

[assembly: XomAreaDefinition(XomAreaName.messagingfd)]
[assembly: XomAreaDefinition(XomAreaName.messagingfdLog)]

namespace xonline.server.messaging.fd
{
    // -----------------------------------------------------------------------------------
    // MessagingApp class - the main application class
    // -----------------------------------------------------------------------------------
    public class MessagingApp : FrontEndApp
    {
        // -------------------------------------------------------------------------------
        // Application_Start - called once when the front door starts up
        // -------------------------------------------------------------------------------
        protected override void OnApplicationStart()
        {
        }

        // -------------------------------------------------------------------------------
        // Application_BeginRequest - called at the beginning of every request
        // -------------------------------------------------------------------------------
        public override void Application_BeginRequest( object sender, EventArgs e )
        {
            // Call the base class
            base.Application_BeginRequest(sender, e);
        }

        // -------------------------------------------------------------------------------
        // Application_EndRequest - called at the end of every request
        // -------------------------------------------------------------------------------
        public override void Application_EndRequest( object sender, EventArgs e )
        {
            // Call the base class
            base.Application_EndRequest(sender, e);
        }
    } 
} 







