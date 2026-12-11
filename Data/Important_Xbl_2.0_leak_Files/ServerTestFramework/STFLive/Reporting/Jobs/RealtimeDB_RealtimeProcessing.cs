using System;
using System.Collections.Specialized;

using ServerTestFramework.Utilities;
using ServerTestFramework.STFLive;

using xonline.common.config;

using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the ReportRealtimeDB: Realtime Processing job
    /// </summary>
    public class RealtimeDB_RealtimeProcessing : ReportingJob
    {

        /// <summary>
        /// Default Constructor
        /// </summary>
        public RealtimeDB_RealtimeProcessing()
        {
            Initialize(null);
        }

        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public RealtimeDB_RealtimeProcessing(ReportingJobParameters reportingJobParams)
        {
            Initialize(reportingJobParams);
        }
        /// <summary>
        /// Initialize Job with parameters if provided
        /// </summary>
        /// <param name="reportingJobParams">Job Parameters</param>
        private void Initialize(ReportingJobParameters reportingJobParams)
        {
            m_ServerName = ReportingCommon.Instance.RealtimeDB.ComponentName;

            m_JobName = @"Realtime Processing";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.RealtimeDB_RealtimeProcessing;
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
        public class RealtimeDB_PurgeFactTables_Params : ReportingJobParameters
        {
            // Enter any parameters here..
        }
    }

}
