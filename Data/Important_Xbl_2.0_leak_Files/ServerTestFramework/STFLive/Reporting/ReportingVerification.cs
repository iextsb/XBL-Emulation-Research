
using System;
using System.Collections.Specialized;
using ServerTestFramework.Database;
using ServerTestFramework.STFLive.Database;


namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// 
    /// </summary>
    public abstract class ReportingVerification : ReportingReferenceObject
    {
        /// <summary>
        /// 
        /// </summary>
        protected bool m_Completed;

        /// <summary>
        /// 
        /// </summary>
        public bool Completed
        {
            get
            {
                return m_Completed;
            }
            set
            {
                lock (this)
                {
                    m_Completed = value;
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        protected int m_HResult;

        /// <summary>
        /// 
        /// </summary>
        public int HResult
        {
            get
            {
                return m_HResult;
            }
            set
            {
                lock (this)
                {
                    m_HResult = value;
                }
            }
        }

        protected string m_Results;
        /// <summary>
        /// The results of this job
        /// </summary>
        public string Results
        {
            get
            {
                return m_Results;
            }
            set
            {
                m_Results = value;
            }
        }

        protected DateTime m_StartTime;

        /// <summary>
        /// When the job was started
        /// </summary>
        public DateTime StartTime
        {
            get
            {
                return m_StartTime;
            }
            set
            {
                m_StartTime = value;
            }
        }

        protected TimeSpan m_RunningTime;
        /// <summary>
        /// How long it took this job to run
        /// </summary>
        public TimeSpan RunningTime
        {
            get
            {
                return m_RunningTime;
            }
            set
            {
                m_RunningTime = value;
            }
        }

        protected String m_JobName;

        /// <summary>
        /// Name of the job
        /// </summary>
        public string JobName
        {
            get
            {
                return m_JobName;
            }            
        }

        protected NameValueCollection m_JobSteps;
        /// <summary>
        /// Job Steps
        /// </summary>
        public NameValueCollection JobSteps
        {
            get
            {
                return m_JobSteps;
            }
            set
            {
                m_JobSteps = JobSteps;
            }

        }

        /// <summary>
        /// Job parameters
        /// </summary>
        protected ReportingJobParameters m_Parameters;

        /// <summary>
        /// Job Parameters
        /// </summary>
        public ReportingJobParameters Parameters
        {
            get
            {
                return m_Parameters;
            }
        }


        /// <summary>
        /// Execute the job
        /// </summary>
        /// <returns>The constructed SQL script to execute the job</returns>
        public virtual string RunJob()                
        {
            // SQL COMMAND:
            //  use msdb
            //  exec sp_start_job '<JOBNAME>'
            return @"exec sp_start_job '" + m_JobName + "'";
        }
       

    }
}