
using System;
using System.Collections.Specialized;
using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the FilterDB:Purge Fact Tables job
    /// </summary>
    public class FilterDB_PurgeFactTables : ReportingJob
    {        

        /// <summary>
        /// Default Constructor
        /// </summary>
        public FilterDB_PurgeFactTables()
        {
            Initialize(null);
        }
        
        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public FilterDB_PurgeFactTables(ReportingJobParameters reportingJobParams)
        {
            Initialize(reportingJobParams);
        }
        /// <summary>
        /// Initialize Job with parameters if provided
        /// </summary>
        /// <param name="reportingJobParams">Job Parameters</param>
        private void Initialize(ReportingJobParameters reportingJobParams)
        {
            m_JobName = @"Fitlerdb: Purge fact tables";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.FilterDB_Purge;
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
        public class FilterDB_PurgeFactTables_Params : ReportingJobParameters
        {
            // Enter any parameters here..
        }
    }
   
}