using System;
using System.Collections.Specialized;

using ServerTestFramework.Utilities;
using ServerTestFramework.STFLive;

using xonline.common.config;

using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the CIQ Datafeed export job
    /// </summary>
    public class CIQDatafeed : ReportingJob
    {        

        /// <summary>
        /// Default Constructor
        /// </summary>
        public CIQDatafeed()
        {
            Initialize(null);
        }
        
        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public CIQDatafeed(ReportingJobParameters reportingJobParams)
        {
            Initialize(reportingJobParams);
        }
        /// <summary>
        /// Initialize Job with parameters if provided
        /// </summary>
        /// <param name="reportingJobParams">Job Parameters</param>
        private void Initialize(ReportingJobParameters reportingJobParams)
        {
            m_ServerName = ReportingCommon.Instance.ReportingDB.ComponentName;

            m_JobName = @"CIQ Datafeed";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.CIQ_Datafeed;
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
        public class CIQDatafeed_Params : ReportingJobParameters
        {
            // Enter any parameters here..
        }
    }
   
}
