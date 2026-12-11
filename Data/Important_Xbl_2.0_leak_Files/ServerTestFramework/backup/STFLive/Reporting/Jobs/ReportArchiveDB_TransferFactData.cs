
using System;
using System.Collections.Specialized;
using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the ReportingDB: Drop Archived Facts job
    /// </summary>
    public class ReportArchiveDB_TransferFactData : ReportingJob
    {        

        /// <summary>
        /// Default Constructor
        /// </summary>
        public ReportArchiveDB_TransferFactData()
        {
            Initialize(null);
        }
        
        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public ReportArchiveDB_TransferFactData(ReportingJobParameters reportingJobParams)
        {
            Initialize(reportingJobParams);
        }
        /// <summary>
        /// Initialize Job with parameters if provided
        /// </summary>
        /// <param name="reportingJobParams">Job Parameters</param>
        private void Initialize(ReportingJobParameters reportingJobParams)
        {
            m_JobName = @"ReportArchiveDB: transfer fact data";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.ReportArchiveDB_TransferFactData;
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
        public class ReportArchiveDB_TransferFactData_Params : ReportingJobParameters
        {
            // Enter any parameters here..
        }
    }
   
}