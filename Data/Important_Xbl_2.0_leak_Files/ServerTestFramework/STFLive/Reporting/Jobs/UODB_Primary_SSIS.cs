using System;
using System.Collections.Specialized;

using ServerTestFramework.Utilities;
using ServerTestFramework.STFLive;

using xonline.common.config;
using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the Daily UODB SSIS job
    /// </summary>
    public class UODB_Primary_SSIS : SSISJob
    {        

        /// <summary>
        /// Default Constructor
        /// </summary>
        public UODB_Primary_SSIS()
        {
            Initialize(null);
        }
        
        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public UODB_Primary_SSIS(ReportingJobParameters reportingJobParams)
        {
            Initialize(reportingJobParams);
        }
        /// <summary>
        /// Initialize Job with parameters if provided
        /// </summary>
        /// <param name="reportingJobParams">Job Parameters</param>
        private void Initialize(ReportingJobParameters reportingJobParams)
        {
            m_ServerName = ReportingCommon.Instance.ReportingSSISDB.ComponentName;

            m_JobName = @"UODB Primary SSIS";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.SSIS_Daily;
            // Set Default Values
            m_Completed = false;
            m_HResult = ReportingJobStatus.Idle;
            m_Results = @"Job not executed yet";       

            if (reportingJobParams != null)
            {
                m_Parameters = reportingJobParams;
            }
        }

       

        /// <summary>
        /// Job parameters specific to this job
        /// </summary>
        public class UODB_Primary_SSIS_Params : ReportingJobParameters
        {
            // Enter any parameters here..
        }
    }
   
}
