//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// HealthCheck.cs
//
// Implementation of HealthCheck for XMachine FD
//
// Jan-09-2011 - Initial Revision
//

using System;
using System.Collections;
using System.Collections.Specialized;

using xonline.common.health;

namespace xonline.server.xmachine.fd
{
    /// <summary>
    /// XMachine Custom Healthcheck
    /// </summary>
    public class XMachineHealthBlock : IHealthBlock
    {
        public ResourceTypeEnum ResourceType
        {
            get { return ResourceTypeEnum.Local; }
        }

        /// <summary>
        /// Healthcheck Entry Point
        /// </summary>
        /// <param name="blockManager"></param>
        /// <param name="blockParams"></param>
        /// <param name="report"></param>
        public void DoCheck(
            HealthBlockManager  blockManager,
            NameValueCollection blockParams,
            HealthReport        report
            )
        {
            // We don't have an extended report
            report.ExtendedReport = null;

            // Indicate that we are healthy
            report.HealthStatus = HealthStatusEnum.Green;
        }
    }

} // xonline.server.xmachine.fd
