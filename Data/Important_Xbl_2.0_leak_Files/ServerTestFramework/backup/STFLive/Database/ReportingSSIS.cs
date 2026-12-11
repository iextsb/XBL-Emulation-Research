using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Database
{
    public class ReportingSSIS : ReportingDatabase
    {
        
        public ReportingSSIS()
        {
            JobQueue = new List<ReportingJob>(10);
            JobThreads = new Hashtable(10);
        }

        ~ReportingSSIS()
        {
            Close();
        }
        
        
        /// <summary>
        /// What type server you are dealing with
        /// </summary>
        public override ReportingMachines ComponentType
        {
            get
            {
                return ReportingMachines.SSIS;
            }
        }

        private string m_ServerName = "";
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

        public SqlConnection Connection
        {
            get { return m_SqlConnection; }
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



        /// <summary>
        /// API to inject an event
        /// </summary>
        /// <param name="type"></param>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public override string InjectEvent(ReportingEventType type, out ReportingReferenceObject reportingRefObject)
        {
            reportingRefObject = null;
            return "";
        }

        /// <summary>
        /// API that injects the next event in a series of events
        /// </summary>
        /// <param name="type"></param>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public override string InjectNextEvent(ReportingEventType type, ref ReportingReferenceObject reportingRefObject)
        {
            return "";
        }

        /// <summary>
        /// Gets a performance counter that is an integer
        /// </summary>
        /// <param name="Counter"></param>
        /// <returns></returns>
        public override int GetIntPerformanceCounter(string Counter)
        {
            return -1;
        }

        /// <summary>
        /// Gets a performance counter that is a floating point number
        /// </summary>
        /// <param name="Counter"></param>
        /// <returns></returns>
        public override float GetFloatPerformanceCounter(string Counter)
        {
            return -0.0f;
        }


        private string m_DatabaseName = "ReportSSISDB";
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

        /// <summary>
        /// Runs a query against the database (all tables).  Returns data for small tables (less than 20 rows), returns counts for all other tables
        /// </summary>
        /// <returns>Query Results</returns>
        public override string RunDebugQuery()
        {
            // TODO: Implement me
            return "";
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
                case ReportingJobType.SSIS_Daily:   // Daily UODB SSIS
                    defaultJobParams = new UODB_Primary_SSIS.UODB_Primary_SSIS_Params();
                    break;
                case ReportingJobType.SSIS_Secondary:  // Weekly UODB SSIS
                    defaultJobParams = new UODB_Secondary_SSIS.UODB_Secondary_SSIS_Params();
                    break;
                case ReportingJobType.SSIS_Realtime:// Realtime SSIS
                    defaultJobParams = new UODB_Realtime_SSIS.UODB_Realtime_SSIS_Params();
                    break;
                case ReportingJobType.SSIS_Music:   // UODB Music SSIS
                    defaultJobParams = new UODB_Music_SSIS.UODB_Music_SSIS_Params();
                    break;
                case ReportingJobType.SSIS_Video:   // UODB Video SSIS
                    defaultJobParams = new UODB_Video_SSIS.UODB_Video_SSIS_Params();
                    break;
                case ReportingJobType.WMIS_Download:// WMIS Download
                    defaultJobParams = new WMIS_Download.WMIS_Download_Params();
                    break;
                case ReportingJobType.SSIS_Accounts:// UODB Accounts SSIS
                    defaultJobParams = new UODB_Accounts_SSIS.UODB_Accounts_SSIS_Params();
                    break;
                case ReportingJobType.SSIS_Offers:  // UODB Offers SSIS
                    defaultJobParams = new UODB_Offers_SSIS.UODB_Offers_SSIS_Params();
                    break;
                case ReportingJobType.SSIS_Purchase:// UODB PURCHASE SSIS
                    defaultJobParams = new UODB_Purchase_SSIS.UODB_Purchase_SSIS_Params();
                    break;
                case ReportingJobType.SCGImportFeed_SSIS:// SCG Import Feed
                    defaultJobParams = new SCGImportFeed_SSIS.SCGImportFeed_SSIS_Params();
                    break;
                case ReportingJobType.SSIS_CdbVideoProcessing:// SSIS Cdb Video Processing
                    defaultJobParams = new CdbVideoProcessing_SSIS.CdbVideoProcessing_SSIS_Params();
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
                case ReportingJobType.SSIS_Daily:   // Daily UODB SSIS                
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SSIS_Secondary:  // Secondary UODB SSIS
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SSIS_Realtime:// Realtime SSIS
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SSIS_Music:   // UODB Music SSIS
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SSIS_Video:   // UODB Video SSIS
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.WMIS_Download:// WMIS Download
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SCGImportFeed_SSIS:// SCG Import Feed
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SSIS_Accounts:// UODB ACCOUNTS SSIS
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SSIS_Offers:  // UODB OFFERS SSIS
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SSIS_Purchase:// UODB PURCHASE SSIS
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SSIS_CdbVideoProcessing:// SSIS Cdb Video Processing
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
            //TODO: Define loader
            reportingRefObject = null; 
            return "";
        }
        /// <summary>
        /// Inserts a certain data set and returns a reference object to that data set
        /// </summary>
        /// <param name="table"></param>
        /// <param name="reportingRefObjectContainer"></param>
        /// <returns></returns>
        public override string InjectData(ReportingDataLoader data, out ReportingReferenceObjectContainer reportingRefObjectContainer)
        {
            //TODO: Again, define loader
            reportingRefObjectContainer = null;
            return "";
        }
        /// <summary>
        /// Inserts a randomly generated reporting data type into that particular database, returns a reference object to that item.
        /// </summary>
        /// <param name="dataType"></param>
        /// <param name="refObjectContainer"></param>
        /// <returns>SQL results of inserting the data</returns>
        public override string InjectSingleRandomData(ReportingDataType dataType, out ReportingReferenceObject reportingRefObject)
        {
            //TODO: Add data object factory
            //TODO: Run SQL to insert the data
            reportingRefObject = null;
            return "";
        }
        /// <summary>
        /// Insters a set of randomly generated data into the database
        /// </summary>
        /// <param name="dataType">Type of data to insert</param>
        /// <param name="count">How many objects to insert</param>
        /// <param name="container">A reference object to this data</param>
        /// <returns>SQL results of inserting that data</returns>
        public override string InjectRandomData(ReportingDataType dataType, long count, out ReportingReferenceObjectContainer reportingRefObjectContainer)
        {
            //TODO: Add data object factory
            //TODO: Run SQL to insert the data
            reportingRefObjectContainer = null;
            return "";
        }
        /// <summary>
        /// Collects information about the current replication status
        /// </summary>
        /// <returns>A string describing any streams present as well as their status</returns>
        public override string ListReplicationStreamsAndStatus()
        {

            return "";
        }

        /// <summary>
        /// Verifies that data represented within the reference object is present in this database
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObject">Object whose data needs verifying</param>
        /// <returns>Description of what was verified</returns>
        public override string Verify(ReportingReferenceObject refObject)
        {            
            return "";
        }
        /// <summary>
        /// Verifies that ALL data represented within the reference object container is present in this database
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObjectContainer">Object whose data needs verifying</param>
        /// <returns>Description fo what was verified</returns>
        public override string Verify(ReportingReferenceObjectContainer refObjectContainer)
        {
            return "";
        }

    }
}
