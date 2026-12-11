//
//  Reporting DB Common Code
//

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;
using System.Data.SqlClient;
using System.Runtime.InteropServices;

using System.Threading;
using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Database
{
    [ComVisible(false)]
    public class ReportingDB : ReportingDatabase
    {
        public static Report Log = new Report("ReportingDB");

        protected string m_ServerName;
        static private string[]  m_StagingTables = {"t_new_account_fact",
                                                                            "t_migrate_account_fact",
                                                                            "t_provision_fact",
                                                                            "t_presence_fact",
                                                                            "t_session_fact",
                                                                            "t_msg_snd_fact",
                                                                            "t_guest_fact",
                                                                            "t_purchase_fact",
                                                                            "t_content_fact"
                                                                            };

        static private string[]  m_FinalFactTables = {"t_rdb_new_account_fact",
                                                                            "t_rdb_migrate_account_fact",
                                                                            "t_rdb_provision_fact",
                                                                            "t_rdb_presence_fact",
                                                                            "t_rdb_session_fact",
                                                                            "t_rdb_msg_snd_fact",
                                                                            "t_rdb_guest_fact",
                                                                            "t_rdb_purchase_fact",
                                                                            "t_rdb_content_fact",
                                                                            "t_rdb_content_xbox360_fact",
                                                                            "t_rdb_user_status_fact"
                                                                            };

        public ReportingDB()
        {
            // Initialize Database objects
            JobQueue = new List<ReportingJob>(10);
            JobThreads = new Hashtable(10);
            
        }

        ~ReportingDB()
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
                return ReportingMachines.Reporting;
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


        private string m_DatabaseName = "ReportingDB";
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
            ReportingJobParameters jobParameters = null;
            // Validate job type for this server            
            switch (jobType)
            {
                // Declare new default parameters for the job
                case ReportingJobType.ReportingDB_GameUsageDaily: // Daily Processing - Game Usage
                    jobParameters = new DailyProcessing_GameUsage.DailyProcessing_GameUsage_Params();
                    break;
                case ReportingJobType.ReportingDB_ArgoUsageDaily:    // Daily Processing - Crux
                    jobParameters = new DailyProcessing_Crux.DailyProcessing_Crux_Params();
                    break;
                case ReportingJobType.ReportingDB_PurgeFact:     // Purge Fact Tables
                    jobParameters = new ReportingDB_PurgeFactTables.ReportingDB_PurgeFactTables_Params();
                    break;
                case ReportingJobType.ReportingDB_DropArchivedFact:     // Drop Archived Fact Tables
                    jobParameters = new ReportingDB_DropArchivedFacts.ReportingDB_DropArchivedFacts_Params();
                    break;
                case ReportingJobType.CIQ_Datafeed:             // CIQ Datafeed
                    jobParameters = new CIQDatafeed.CIQDatafeed_Params();
                    break;
                case ReportingJobType.SCGExport_SSIS:           // SCG Export SSIS Job
                    jobParameters = new SCGExport_SSIS.SCGExport_SSIS_Params();
                    break;
                default:
                    // Invalid Job Type for this database
                    throw new Exception("Invalid Job Type. This specified job does not exist on this database");
            }
            return QueueJob(jobType, jobParameters);    // Queue Job with parameters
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
                case ReportingJobType.ReportingDB_GameUsageDaily: // Daily Processing - Game Usage
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.ReportingDB_ArgoUsageDaily:    // Daily Processing - Crux
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.ReportingDB_PurgeFact:     // Purge Fact Tables
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.ReportingDB_DropArchivedFact:     // Drop Archived Fact Tables
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.CIQ_Datafeed:             // CIQ Datafeed
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.SCGExport_SSIS:           // SCG Export SSIS Job
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                default:
                    // Invalid Job Type for this database
                    throw new Exception("Invalid Job Type. This specified job does not exist on this database");
            }

            // Force synchronized access to job list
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

        /// <summary>
        /// Confirm all staging tables exist
        /// </summary>
        /// <param name="szReplicationProvider">Replication Provider Name</param>
        /// <returns>void</returns>
        public bool ConfirmStagingTables(string  szReplicationProvider)
        {
            bool bReturn = true;
            
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = Connection;
            Cmd.CommandType = CommandType.Text;

            foreach (string szTableName in m_StagingTables)
            {
                string szFullTableName = string.Format("{0}_{1}", szTableName, szReplicationProvider);

                Cmd.CommandText   = string.Format("select count(*) from dbo.sysobjects where id = object_id(N'[dbo].[{0}]') and OBJECTPROPERTY(id, N'IsUserTable') = 1", szFullTableName);
                int iNum = (int) Cmd.ExecuteScalar();

                if(iNum ==0 )
                {
                    bReturn = false;
                    Log.Warn("{0} doesn't exisit", szFullTableName);
                }
                else
                {
                    Log.Info("{0} does exisit", szFullTableName);
                }
            }

            return bReturn;
        }

        /// <summary>
        /// Delete all staging tables if data is newer than dtWhen
        /// </summary>
        /// <param name="szReplicationProvider">Replication Provider Name</param>
        /// <returns>void</returns>
        public void DeleteStagingTables(string  szReplicationProvider, DateTime dtWhen)
        {
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = Connection;
            Cmd.CommandType = CommandType.Text;

            foreach (string szTableName in m_StagingTables)
            {
                string szFullTableName = string.Format("{0}_{1}", szTableName, szReplicationProvider);

                switch(szTableName)
                {
                    case "t_presence_fact":
                    case "t_session_fact":
                        Cmd.CommandText   = string.Format("delete from {0} where dt_start >= '{1}'", szFullTableName, dtWhen);
                        break;

                    default:
                        Cmd.CommandText   = string.Format("delete from {0} where dt_when >= '{1}'", szFullTableName, dtWhen);
                        break;
                    
                }
                Cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Delete all final fact tables if data is newer than iDate
        /// </summary>
        /// <returns>void</returns>
        public void DeleteFinalFactTables(int iDate)
        {
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = Connection;
            Cmd.CommandType = CommandType.Text;

            foreach (string szTableName in m_FinalFactTables)
            {
                Cmd.CommandText   = string.Format("delete from {0} where i_date >= {1}", szTableName, iDate);
                Cmd.ExecuteNonQuery();
            }
        }

    }
}
