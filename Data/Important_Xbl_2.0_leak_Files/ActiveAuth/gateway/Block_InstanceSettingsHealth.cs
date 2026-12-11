using System;
using System.Configuration;
using System.Collections.Specialized;
using xonline.server.activeauth.common;
using xonline.common.health;

namespace xonline.server.activeauth.gateway
{
    // -----------------------------------------------------------------------------------
    // AuthSGInstanceSettingsHealth class holds information about the AuthSG instance for
    // this service bank.
    // -----------------------------------------------------------------------------------
    public class AuthSGInstanceSettingsHealth : IHealthBlock
    {
        public ResourceTypeEnum ResourceType 
        { 
            get { return ResourceTypeEnum.Local; }
        }

        public void DoCheck(
            HealthBlockManager  blockManager,
            NameValueCollection blockParams,
            HealthReport        report)
        {
            AuthSGInstanceSettingsHealthReport instanceReport = new AuthSGInstanceSettingsHealthReport();
            report.ExtendedReport = instanceReport;            

            try
            {
                instanceReport.authSGInstanceName = AuthConfig.InstanceName;
                instanceReport.authSGMaxConcurrentConnections = AuthConfig.MaxConcurrentConnections;
                instanceReport.authSGEnableRequestPipelining = AuthConfig.EnableRequestPipelining;
                report.HealthStatus = HealthStatusEnum.Green;
            }
            catch (ConfigurationErrorsException ex)
            {
                report.ErrorDetails = String.Format("Error accessing authSG instance settings: \n{0}", ex.ToString());
                report.HealthStatus = HealthStatusEnum.Red;
            }
        }
    }

    public class AuthSGInstanceSettingsHealthReport : IExtendedHealthReport
    {
        public string authSGInstanceName;
        public int authSGMaxConcurrentConnections;
        public bool authSGEnableRequestPipelining;

        public AuthSGInstanceSettingsHealthReport()
            : base()
        {
            authSGInstanceName = String.Empty;            
        }
    }
}

