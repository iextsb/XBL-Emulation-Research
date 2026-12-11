using System;
using System.Collections.Specialized;

using ServerTestFramework.Utilities;
using ServerTestFramework.STFLive;

using xonline.common.config;

using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the Olap Partition tool creation job
    /// </summary>
    public class OlapCubeGeneration : ReportingJob
    {        

        /// <summary>
        /// Default Constructor
        /// </summary>
        public OlapCubeGeneration()
        {
            Initialize(null);
        }
        
        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public OlapCubeGeneration(ReportingJobParameters reportingJobParams)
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

            m_JobName = @"OlapCubeGeneration";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.OlapCubeGeneration;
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
        public class OlapCubeGeneration_Params : ReportingJobParameters
        {
            // Enter any parameters here..
        }
    }
   
}
