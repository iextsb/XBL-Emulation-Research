
using System;
using System.Collections.Specialized;

using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the WMIS Download job
    /// </summary>
    public class WMIS_Download : ReportingJob
    {        

        /// <summary>
        /// Default Constructor
        /// </summary>
        public WMIS_Download()
        {
            Initialize(null);
        }
        
        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public WMIS_Download(ReportingJobParameters reportingJobParams)
        {
            Initialize(reportingJobParams);
        }
        /// <summary>
        /// Initialize Job with parameters if provided
        /// </summary>
        /// <param name="reportingJobParams">Job Parameters</param>
        private void Initialize(ReportingJobParameters reportingJobParams)
        {
            m_JobName = @"WMIS Download";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.WMIS_Download;
            m_ServerName = ReportingCommon.Instance.ReportingSSISDB.ComponentName;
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
        public class WMIS_Download_Params : ReportingJobParameters
        {
            // Enter any parameters here..
        }
    }
   
}