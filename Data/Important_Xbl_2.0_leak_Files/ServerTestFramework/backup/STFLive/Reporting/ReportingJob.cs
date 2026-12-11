
using System;
using System.Data;
using System.Collections.Specialized;
using System.Threading;

using Microsoft.SqlServer.Management.Smo;
using Microsoft.SqlServer.Management.Smo.Agent;

using ServerTestFramework.Database;
using ServerTestFramework.STFLive.Database;

namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// Job Status
    /// </summary>
    public enum ReportingJobStatus
    {
        Idle,
        Running,
        Completed,
        Failed
    }


    /// <summary>
    /// 
    /// </summary>
    public abstract class ReportingJob
    {
        public static Report Log = new Report("ReportingJob");

        /// <summary>
        /// Using .NET built-in Job class internally
        /// </summary>
        protected Microsoft.SqlServer.Management.Smo.Agent.Job m_SQLJob;
        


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
        protected ReportingJobStatus m_HResult;

        /// <summary>
        /// 
        /// </summary>
        public ReportingJobStatus HResult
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

        protected String m_ServerName;

        /// <summary>
        /// Name of Server the job runs in
        /// </summary>
        public string ServerName
        {
            get
            {
                return m_ServerName;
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

        /// <summary>
        /// Job Type
        /// </summary>
        protected ReportingJobType m_JobType;
        public ReportingJobType JobType
        {
            get
            {
                return m_JobType;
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
            // Use SQL SMO object to run job
            // Get Server Object
            Microsoft.SqlServer.Management.Smo.Server sqlServer;

            // Get JobServer
            Microsoft.SqlServer.Management.Smo.Agent.JobServer jobServer;

            // Connect to that server
            sqlServer = new Microsoft.SqlServer.Management.Smo.Server(m_ServerName);
            jobServer = sqlServer.JobServer;

            // Get Job
            m_SQLJob = jobServer.Jobs[JobName];

            // Run Job if it exists
            if (m_SQLJob != null)
            {
                m_HResult = ReportingJobStatus.Running;
                m_StartTime = DateTime.Now;
                m_Completed = false;
                m_SQLJob.Start();
            }
            else
            {
                // Error if job not found
                throw new Exception("Error: Job '" + JobName + "' was not found in server '" + m_ServerName + "'");
            }

            return "";
        }

        /// <summary>
        /// Stop the job if it's currently executing
        /// </summary>
        public virtual void StopJob()
        {
            // Use SQL SMO object to run job
            // Get Server Object
            Microsoft.SqlServer.Management.Smo.Server sqlServer;

            // Get JobServer
            Microsoft.SqlServer.Management.Smo.Agent.JobServer jobServer;

            // Connect to that server
            sqlServer = new Microsoft.SqlServer.Management.Smo.Server(m_ServerName);
            jobServer = sqlServer.JobServer;

            // Get Job
            m_SQLJob = jobServer.Jobs[JobName];

            // Stop Job if it exists
            if (m_SQLJob != null)
            {
                m_HResult = ReportingJobStatus.Failed;
                m_RunningTime = DateTime.Now.Subtract(m_StartTime);
                m_Completed = false;
                try
                {
                    m_SQLJob.Stop();
                }
                catch (Exception)
                {
                    // Continue to stop despite Exceptions (Most likely a disconnect or the job was already stopped)
                    
                }
            }
            else
            {
                // Error if job not found
                throw new Exception("Error: Job '" + JobName + "' was not found in server '" + m_ServerName + "'");
            }
        }//StopJob()


        /// <summary>
        /// Update job status
        /// </summary>
        public virtual void UpdateStatus()
        {
            DataTable jobResults; DataTableReader reader;            

            // Use SQL SMO object to run job
            // Get Server Object
            Microsoft.SqlServer.Management.Smo.Server sqlServer;

            // Get JobServer
            Microsoft.SqlServer.Management.Smo.Agent.JobServer jobServer;

            // Connect to that server
            sqlServer = new Microsoft.SqlServer.Management.Smo.Server(m_ServerName);
            jobServer = sqlServer.JobServer;
            jobServer.Refresh();

            // Get Job
            m_SQLJob = jobServer.Jobs[JobName];

            // Run Job if it exists
            if (m_SQLJob != null)
            {
                // UPDATE JOB STATUS
                m_Completed = false;
                m_Results = m_SQLJob.CurrentRunStep;                
                // SQL RUN STATUS 1 = SUCCESS, 0 = FAILED, 3 = CANCELED, 4 = IN PROGRESS, 5 = UNKNOWN
                if (m_SQLJob.CurrentRunStatus == JobExecutionStatus.Executing)
                {
                     m_HResult = ReportingJobStatus.Running;
                     m_Results = "STARTING JOB";
                }
                else{
                    switch (m_SQLJob.LastRunOutcome)
                    {
                        case CompletionResult.Succeeded:
                            m_Completed = true;                            
                            m_HResult = ReportingJobStatus.Completed;                        
                            break;
                        case CompletionResult.InProgress:
                            m_HResult = ReportingJobStatus.Running;                            
                            break;
                        default:
                            m_HResult = ReportingJobStatus.Failed;                            
                            break;
                    }
                    // Get job history results
                    jobResults = m_SQLJob.EnumHistory();
                    reader = jobResults.CreateDataReader();
                    if (reader.Read())
                    {
                        m_Results = reader.GetString(reader.GetOrdinal("Message"));
                    }
                    else
                    {
                        m_Results = "Unable to find job execution details.";
                    }
                    reader = null;
                    jobResults = null;                    
                }
                m_RunningTime = DateTime.Now.Subtract(m_StartTime);
            }
            else
            {
                // Error if job not found
                throw new Exception("Error: Job '" + JobName + "' was not found in server '" + m_ServerName + "'");
            }
        }


       
        /// <summary>
        /// Execute the job
        /// </summary>
        /// <returns>JobExecutionStatus</returns>
        public virtual CompletionResult InvokeJob()                
        {
            StartTime = DateTime.Now;
            
            Server        myServer;
            //ServerConnection myServerConn;
            JobServer   myJobServer;
            Microsoft.SqlServer.Management.Smo.Agent.Job             myJob=null;

            myServer = new Server(ServerName);
            myJobServer = myServer.JobServer;

            myJob = myJobServer.Jobs[JobName];
            
            if(myJob != null)
            {
                myJob.Start();
                while(true)
                {
                    Thread.Sleep(1000);

                    myJob.Refresh();
                    if(myJob.CurrentRunStatus ==   JobExecutionStatus.Idle)
                        break;
                }
            }

            RunningTime  = DateTime.Now.Subtract(StartTime);
            Completed = true;

            switch(myJob.LastRunOutcome)
            {
                case CompletionResult.Cancelled:
                    Log.Warn("Job  Cancelled.");
                    break;

                case CompletionResult.Failed:
                    Log.Warn("Job  Failed.");
                    break;

                case CompletionResult.InProgress:
                    Log.Warn("Job  InProgress.");
                    break;

                case CompletionResult.Retry:
                    Log.Warn("Job  Retry.");
                    break;

                case CompletionResult.Succeeded:
                    Log.Info("Job  Succeeded.");
                    break;

                case CompletionResult.Unknown:
                    Log.Warn("Job  Unknown.");
                    break;
            }
            
            return myJob.LastRunOutcome;
        }       

    }
}
