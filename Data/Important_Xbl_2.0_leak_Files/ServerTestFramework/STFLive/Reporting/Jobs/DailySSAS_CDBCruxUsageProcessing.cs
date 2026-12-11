
using System;
using System.Collections.Specialized;
using ServerTestFramework.STFLive.Database;

using xonline.common.config;

namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the OLAP CDB CRUXUSAGE CUBE daily processing job
    /// </summary>
    public class DailySSAS_CDBCruxUsageProcessing : OlapJob
    {        

        /// <summary>
        /// Default Constructor
        /// </summary>
        public DailySSAS_CDBCruxUsageProcessing()
        {
            Initialize(null);
        }
        
        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public DailySSAS_CDBCruxUsageProcessing(ReportingJobParameters reportingJobParams)
        {
            Initialize(reportingJobParams);

        }

        /// <summary>
        /// Initialize Job with parameters if provided
        /// </summary>
        /// <param name="reportingJobParams">Job Parameters</param>
        private void Initialize(ReportingJobParameters reportingJobParams)
        {
            m_ServerName = ReportingCommon.Instance.ReportingOLAPDB.ComponentName;

            m_JobName = @"Daily SSAS CdbCruxUsage processing";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.OlapDB_SSASCDBCruxUsageDaily;
            // Set Default Values
            m_Completed = false;
            m_HResult = ReportingJobStatus.Idle;
            m_Results = @"Job not executed yet";
            m_OlapDatabaseName = "OlapCdbCruxUsage";
            m_ProcessXMLFile = "ProcessOlapCdbCruxUsage.xml";
            if (reportingJobParams != null)
            {
                m_Parameters = reportingJobParams;
            }
        }

       

        /// <summary>
        /// Job parameters specific to this job
        /// </summary>
        public class DailySSAS_CDBCruxUsageProcessing_Params : OlapJobParameters
        {
            // Enter any parameters here..
        }
    } 
}