//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// XMachineApp.cs
//
// Implementation of XMachineApp Class for XMachine FD
//
// Jan-09-2011 - Initial Revision
//

using System;
using System.Web;

using xonline.common.config;
using xonline.common.installer;
using xonline.common.mgmt;
using xonline.common.service;

[assembly: XomIisInstallerAttribute( Interface.xmachine )]
[assembly: XomIisInstallerAttribute( Interface.xmachine_int )]
[assembly: ConfigAttribute(Component.xmachine)]

[assembly: XomAreaDefinition(XomAreaName.log)]
[assembly: XomAreaDefinition(XomAreaName.xmachine)]

namespace xonline.server.xmachine.fd
{
    /// <summary>
    /// XMachine FD FrontEndApp Implementation
    /// </summary>
    public class XMachineApp : FrontEndApp
    {
        ///
        /// OnApplicationStart - called once when the front door starts up
        /// 
        protected override void OnApplicationStart()
        {
            Xom.Trace(
                XomAreaName.xmachine, 
                LogLevel.L_NORMAL, 
                "XMachine Front Door Started"
                );
        }

        ///
        /// Application_BeginRequest - called at the beginning of every request
        ///
        public override void Application_BeginRequest( object sender, EventArgs e )
        {
            Xom.Trace(
                XomAreaName.xmachine, 
                LogLevel.L_NORMAL, 
                "BeginRequest(" + HttpContext.Current.Request.RawUrl + ")"
                );

            // Call the base class
            base.Application_BeginRequest( sender, e );
        }

        ///
        /// Application_EndRequest - called at the end of every request
        /// 
        public override void Application_EndRequest( object sender, EventArgs e )
        {
            Xom.Trace(
                XomAreaName.xmachine, 
                LogLevel.L_NORMAL, 
                "EndRequest(" + HttpContext.Current.Request.RawUrl + "), " +
                MillisecondsElapsed.ToString() + " ms"
                );

            // Call the base class
            base.Application_EndRequest( sender, e);
        }

        ///
        /// Application_End - Called when application is shutting down.
        /// 
        public override void Application_End( object sender, EventArgs e )
        {
            Xom.Trace(
                XomAreaName.xmachine,
                LogLevel.L_NORMAL,
                "XMachine Front Door Terminated"
                );
            base.Application_End( sender, e );
        }
    }
} // xonline.server.xmachine.fd

