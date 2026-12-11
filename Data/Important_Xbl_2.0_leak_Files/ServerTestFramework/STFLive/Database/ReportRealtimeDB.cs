using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Database
{
    /// <summary>
    /// Reporting Realtime Database Object
    /// </summary>
    public class ReportRealtimeDB : ServerTestFramework.STFLive.Reporting.ReportingDatabase 
    {
        protected string m_ServerName;

        private string m_DatabaseName = "ReportRealtimeDB";
        /// <summary>
        /// The SQL name of the database (note: NOT THE MACHINE NAME)
        /// </summary>
        public override string DatabaseName
        {
            get
            {
                return m_DatabaseName;
            }
            set
            {
                m_DatabaseName = value;
            }
        }

        public ReportRealtimeDB()
        {
            JobQueue = new List<ReportingJob>(10);
            JobThreads = new Hashtable(10);
        }

        ~ReportRealtimeDB()
        {
            Close();
        }

        public void ConnectToServer(string serverName)
        {
            this.ConnectToServer(serverName, m_DatabaseName);
        }

        // BUGBUG: Probably should be an enum rather than a string (to reduce the chance that we'll have a bug
        // trying to connect to a non-existant DB when we switch environments)
        public void ConnectToServer(string serverName, string database)
        {
            m_ServerName = serverName;
            m_DatabaseName = database;
            m_SqlConnection = new SqlConnection("server=" + serverName + ";database=" + database + ";Integrated Security=SSPI");
            m_SqlConnection.Open();
        }

        public void Close()
        {
            // m_SqlConnection could be null
            if (m_SqlConnection != null && m_SqlConnection.State != ConnectionState.Closed)
            {
                try
                {
                    m_SqlConnection.Close();
                }
                catch
                {
                    // do nothing here
                }
                finally
                {
                    m_SqlConnection = null;
                }
            }

            CloseJobQueueThreads();
        }

        public SqlConnection Connection
        {
            get { return m_SqlConnection; }
        }

        public System.Data.ConnectionState ConnectionState
        {
            get { return m_SqlConnection.State; }
        }

        /// <summary>
        /// What type server you are dealing with
        /// </summary>
        public override ReportingMachines ComponentType
        {
            get
            {
                return ReportingMachines.Realtime;
            }
        }

        /// <summary>
        /// The name of the server you are dealing with
        /// </summary>
        public override string ComponentName
        {
            get
            {
                return m_ServerName;
            }
        }




        /// <summary>
        /// Runs a query against the database (all tables).  Returns data for small tables (less than 20 rows), returns counts for all other tables
        /// </summary>
        /// <returns>Query Results</returns>
        public override string RunDebugQuery() 
        {
            throw new Exception("This functionality is not currently available");
        }
      
        /// <summary>
        /// Queues a job to be run using the default parameters for that job (specific to that job)
        /// Validates that this job can be run on this server
        /// </summary>
        /// <param name="jobType">Type of job to be run</param>
        /// <returns>Could job be queued</returns>
        public override ReportingJob QueueJob(ReportingJobType jobType)
        {
            ReportingJobParameters defaultJobParams = null;
            switch (jobType)
            {
                case ReportingJobType.RealtimeDB_RealtimeProcessing:   // Realtime Processing
                    defaultJobParams = new RealtimeDB_RealtimeProcessing.RealtimeDB_PurgeFactTables_Params();
                    break;
                case ReportingJobType.RealtimeDB_PurgeFact:             // Realtime Purge Fact Tables
                    defaultJobParams = new RealtimeDB_PurgeFactTables.RealtimeDB_PurgeFactTables_Params();
                    break;
                
                default:
                    // Invalid Job Type for this database
                    throw new Exception("Invalid Job Type. This specified job does not exist on this database");
            }

            return QueueJob(jobType, defaultJobParams);       
        }
        /// <summary>
        /// Queues a job to be run using the specified parameters for that job (specific to that job)
        /// Validates that this job can be run on this server
        /// </summary>
        /// <param name="jobType">Type of job to be run</param>
        /// <returns>Could job be queued</returns>
        public override ReportingJob QueueJob(ReportingJobType jobType, ReportingJobParameters jobParameters)
        {
            ReportingJob retVal = null;
            bool jobExists = false;

            // Get job factory instance
            ReportingJobFactory jobFactory = ReportingJobFactory.Instance;

            // Validate job type for this server            
            switch (jobType)
            {
                // Create job through factory
                case ReportingJobType.RealtimeDB_RealtimeProcessing:   // Realtime Processing
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.RealtimeDB_PurgeFact:             // Realtime Purge Fact Tables
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;

                default:
                    // Invalid Job Type for this database
                    throw new Exception("Invalid Job Type. This specified job does not exist on this database");
            }
             // Enforce synchronized access
            lock (JobQueue)
            {
                // Verify that job type is not already in queue
                for (int i = 0; i < JobQueue.Count; i++)
                {
                    if ((retVal.JobName == JobQueue[i].JobName) && (JobQueue[i].Parameters.Equals(jobParameters)))
                    {
                        retVal = null;          // Use existing job in queue
                        retVal = JobQueue[i];
                        jobExists = true;
                    }
                }
                if (!jobExists)
                {
                    JobQueue.Add(retVal);   // Add new job to database queue
                }
            }

            return retVal;
        }

        
        /// <summary>
        /// Inserts a certain data set and returns a reference object to that data set
        /// </summary>
        /// <param name="row"></param>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public override string InjectSingleData(ReportingDataLoader data, out ReportingReferenceObject reportingRefObject)
        {
            throw new Exception("This functionality is not currently available");
        }
        /// <summary>
        /// Inserts a certain data set and returns a reference object to that data set
        /// </summary>
        /// <param name="table"></param>
        /// <param name="reportingRefObjectContainer"></param>
        /// <returns></returns>
        public override string InjectData(ReportingDataLoader data, out ReportingReferenceObjectContainer reportingRefObjectContainer)
        {
            throw new Exception("This functionality is not currently available");
        }
        /// <summary>
        /// Inserts a randomly generated reporting data type into that particular database, returns a reference object to that item.
        /// </summary>
        /// <param name="dataType"></param>
        /// <param name="refObjectContainer"></param>
        /// <returns>SQL results of inserting the data</returns>
        public override string InjectSingleRandomData(ReportingDataType dataType, out ReportingReferenceObject reportingRefObject)
        {
            throw new Exception("This functionality is not currently available");
        }
        /// <summary>
        /// Insters a set of randomly generated data into the database
        /// </summary>
        /// <param name="dataType">Type of data to insert</param>
        /// <param name="count">How many objects to insert</param>
        /// <param name="container">A reference object to this data</param>
        /// <returns>SQL results of inserting that data</returns>
        public override string InjectRandomData(ReportingDataType dataType, long count, out ReportingReferenceObjectContainer container)
        {
            throw new Exception("This functionality is not currently available");
        }
        /// <summary>
        /// Collects information about the current replication status
        /// </summary>
        /// <returns>A string describing any streams present as well as their status</returns>
        public override string ListReplicationStreamsAndStatus()
        {
            throw new Exception("This functionality is not currently available");
        }
        /// <summary>
        /// Verifies that data represented within the reference object is present in this database
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObject">Object whose data needs verifying</param>
        /// <returns>Description of what was verified</returns>
        public override string Verify(ReportingReferenceObject refObject)
        {
            throw new Exception("This functionality is not currently available");
        }
        /// <summary>
        /// Verifies that ALL data represented within the reference object container is present in this database
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObjectContainer">Object whose data needs verifying</param>
        /// <returns>Description fo what was verified</returns>
        public override string Verify(ReportingReferenceObjectContainer refObjectContainer)
        {
            throw new Exception("This functionality is not currently available");
        }



    }
}
