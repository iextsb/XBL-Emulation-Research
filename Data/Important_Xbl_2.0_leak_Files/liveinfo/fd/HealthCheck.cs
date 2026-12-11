/*
 * Copyright (c) 2008 Microsoft Corporation
 *
 * LiveInfo FD Service
 *
 * HealthCHeck.cs
 *
 * Implementation of HealthCheck for LiveInfo FD
 *
 */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;

using xonline.common.config;
using xonline.common.health;

namespace xonline.server.liveinfo.fd
{
    public class LiveInfoHealthCheck : IHealthBlock
    {
        public ResourceTypeEnum ResourceType
        {
            get { return ResourceTypeEnum.Local; }
        }

        public void DoCheck(
            HealthBlockManager  blockManager,
            NameValueCollection blockParams,
            HealthReport        report
            )
        {
            // Allocate structure for LiveInfo specific Health report
            LiveInfoHealthCheckReport myReport = new LiveInfoHealthCheckReport();

            // Make sure that the standard report points to the custom
            // report as well
            report.ExtendedReport = myReport;

            // File in the report with the interesting data
            myReport.ClientConfigCount              = GetLiveConfig.ClientConfigCount;
            myReport.ClientConfigRefreshTime        = GetLiveConfig.ClientConfigRefreshTime.ToString();
            myReport.ClientConfigRefreshFailedTime  = GetLiveConfig.ClientConfigRefreshFailedTime.ToString();
            myReport.ClientConfigRefreshCount       = GetLiveConfig.ClientConfigRefreshCount;
            myReport.ClientConfigRefreshFailedCount = GetLiveConfig.ClientConfigRefreshFailedCount;
            myReport.ClientHealthCheckConfigs       = GetLiveConfig.ClientHealthCheckConfigs;
            myReport.NACLLoadedTitles               = GetNetworkAuthorizationList.GetLoadedTitleList();
            myReport.NACLMisconfiguredTitles        = GetNetworkAuthorizationList.GetMisconfiguredTitleList();

            // Assume that we are healthy and then change that latter
            report.HealthStatus = HealthStatusEnum.Green;

            if(!GetNetworkAuthorizationList.IsLoadedSuccessfully() || myReport.NACLMisconfiguredTitles.Count > 0)
            {
                report.ErrorDetails = "NACL had problems loading from the database  Check the endpoints for tht titles in the misconfigured list.";
                report.HealthStatus = HealthStatusEnum.Red;
            }

            // Failure to re-load the NPDB database means something has gone wrong
            if (GetLiveConfig.ClientConfigRefreshTime < GetLiveConfig.ClientConfigRefreshFailedTime)
            {
                report.ErrorDetails = "A failed reload from NPDB has occurred more recently than a successful load from NPDB. Exception=: " + GetLiveConfig.ClientConfigRefreshException.Message;
                report.HealthStatus = HealthStatusEnum.Yellow;
            }

            if (myReport.ClientConfigCount > GetLiveConfig.ClientConfigLimit)
            {
                report.ErrorDetails = "The client config count: " + myReport.ClientConfigCount.ToString() +  " limit: " + GetLiveConfig.ClientConfigLimit.ToString() + " has been exceeded: " + GetLiveConfig.ClientConfigRefreshException.Message;
                report.HealthStatus = HealthStatusEnum.Yellow;
            }
        }
    }

    // Custom Healthcheck report for the LiveInfoHealthCHeck block
    public class LiveInfoHealthCheckReport : IExtendedHealthReport
    {
        public uint                 ClientConfigCount;
        public string               ClientConfigRefreshTime;
        public string               ClientConfigRefreshFailedTime;
        public uint                 ClientConfigRefreshCount;
        public uint                 ClientConfigRefreshFailedCount;
        public List<LiveHiveConfig> ClientHealthCheckConfigs;
        public List<uint>           NACLLoadedTitles;
        public List<uint>           NACLMisconfiguredTitles;
    }

}
