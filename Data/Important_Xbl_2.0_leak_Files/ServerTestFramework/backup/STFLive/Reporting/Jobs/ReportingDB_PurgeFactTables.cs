
using System;
using System.Collections.Specialized;
using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the ReportingDB:Purge Fact Tables job
    /// </summary>
    public class ReportingDB_PurgeFactTables : ReportingJob
    {        

        /// <summary>
        /// Default Constructor
        /// </summary>
        public ReportingDB_PurgeFactTables()
        {
            Initialize(null);
        }
        
        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public ReportingDB_PurgeFactTables(ReportingJobParameters reportingJobParams)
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
            m_JobName = @"ReportingDB: Purge Fact Tables";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.ReportingDB_PurgeFact;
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
        public class ReportingDB_PurgeFactTables_Params : ReportingJobParameters
        {
            // Enter any parameters here..
        }
    }
   
}