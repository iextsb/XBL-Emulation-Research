// Common Reporting Class and Interfaces
using System;
using System.Threading;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Database;
using ServerTestFramework.STFLive;
using xonline.common.config;

namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// The current machines that are in some way involved in reporting
    /// </summary>
    public enum ReportingMachines
    {
        /// <summary>
        /// Uninitialized value
        /// </summary>
        Uninitialized,
        /// <summary>
        /// Client - Source for most server side events
        /// Hey, I can dream, can't I?
        /// </summary>
        Client,
        /// <summary>
        /// XBOS -
        /// Content Referral, Argo Licensing, etc.
        /// </summary>
        Xbos,
        /// <summary>
        /// XUACS -
        /// 
        /// </summary>
        Xuacs,
        /// <summary>
        /// XCBK -
        /// Account Provisioning/Deprovisioning
        /// </summary>
        Xcbk,
        /// <summary>
        /// Presence -
        /// TitleStart/TitleEnd, SessionStart/SessionEnd, GuestChanges, Messaging
        /// </summary>
        PresenceINH,
        /// <summary>
        /// StringServer -
        /// Fusion, Banner Click/View/Purchase
        /// </summary>
        StringSvr,
        /// <summary>
        /// WMIS -
        /// All argo related metadata
        /// </summary>
        WMIS,
        /// <summary>
        /// UODB -
        /// All user related data, achievements, etc.
        /// </summary>
        UODB,
        /// <summary>
        /// ProductDB -
        /// All product data, offers, etc.
        /// </summary>
        ProductDB,
        /// <summary>
        /// Cleanser -
        /// Server where all of the INH/Frontdoor data is collected
        /// </summary>
        Cleanser,
        /// <summary>
        /// SSIS -
        /// Server where all of the UODB and WMIS data is collected
        /// </summary>
        SSIS,
        /// <summary>
        /// FilterDB, distribution location for data passing through the cleansers
        /// </summary>
        Filter,
        /// <summary>
        /// Main reporting database
        /// </summary>
        Reporting,
        /// <summary>
        /// Main aggregation database
        /// </summary>
        OLAP,
        /// <summary>
        /// IIS Server that serves out reports
        /// </summary>
        Rosetta,
        /// <summary>
        /// Archive database for the reporting database
        /// </summary>
        Archive,
        /// <summary>
        /// Realtime reports database
        /// </summary>
        Realtime

    }

    /// <summary>
    /// Xbox Live Reports
    /// </summary>
    public enum XBLReports
    {
        AchievementSummary,
        ContractualPartners,
        FirstTitlePlayed,
        LastWebActivity,
        MarketplaceDownloadSummary,
        MarketplaceScorecard,
        MarketRedeemedContentTitleOffer,
        MarketRedeemedContentTypeTier,
        MusicRoyalty,
        PublisherTitleUsageDaily,
        PublisherTitleUsageMonthly,
        RealTimeAccounts,
        RealTimeTitleUsage,
        SubscriberLife,
        TitleUsageDetails,
        TitleUsageSummary,
        VideoRoyalty,
        VideoStudio,
        VisitorFrequency,
        Xbox1DownloadDetails,
        XboxAccountSummary
    }

    /// <summary>
    /// Interface for all servers or machines interacting with Reporting
    /// </summary>
    public interface IReportingComponent
    {
        /// <summary>
        /// What server you are dealing with
        /// </summary>
        ReportingMachines ComponentType
        {
            get;
        }

        /// <summary>
        /// The name of the server you are dealing with
        /// </summary>
        string ComponentName
        {
            get;
        }

        /// <summary>
        /// API to inject an event
        /// </summary>
        /// <param name="type"></param>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        string InjectEvent(ReportingEventType type, out ReportingReferenceObject reportingRefObject);
        /// <summary>
        /// API that injects the next event in a series of events
        /// </summary>
        /// <param name="type"></param>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        string InjectNextEvent(ReportingEventType type, ref ReportingReferenceObject reportingRefObject);
        /// <summary>
        /// Gets a performance counter that is an integer
        /// </summary>
        /// <param name="Counter"></param>
        /// <returns></returns>
        int    GetIntPerformanceCounter(string Counter);
        /// <summary>
        /// Gets a performance counter that is a floating point number
        /// </summary>
        /// <param name="Counter"></param>
        /// <returns></returns>
        float  GetFloatPerformanceCounter(string Counter);
    }

    /// <summary>
    /// A class defining database servers iwthin reporting
    /// </summary>
    public abstract class ReportingDatabase : IReportingComponent
    {
        // SQL Connection object for internal use only
        protected SqlConnection m_SqlConnection;

        // New items
        /// <summary>
        /// The SQL name of the database (note: NOT THE MACHINE NAME)
        /// </summary>
        public abstract string DatabaseName
        {
            get;
            set;
        } 

        /// <summary>
        /// List of jobs to execute
        /// </summary>        
        protected List<ReportingJob> JobQueue;

        /// <summary>
        /// Hashtable to store Reporting Job threads
        /// </summary>
        protected Hashtable JobThreads;

        /// <summary>
        /// Close any internal items. This must be called somewhere inside the destructor of derived classes.
        /// </summary>
        protected virtual void CloseJobQueueThreads()
        {
           
            // Destroy Job queue
            if (JobQueue != null)
            {
                // Kill any threads
                if (JobThreads != null)
                {
                    foreach (ReportingJob j in JobQueue)
                    {
                        if (JobThreads.Contains(j.JobName))
                        {
                            ((Thread)JobThreads[j.JobName]).Abort();
                        }
                    }
                    JobThreads.Clear();
                }


                JobQueue.Clear();
            }
            JobQueue = null;
            JobThreads = null;
        }

        // Overridden members

        /// <summary>
        /// Runs a query against the database (all tables).  Returns data for small tables (less than 20 rows), returns counts for all other tables
        /// </summary>
        /// <returns>Query Results</returns>
        public abstract string RunDebugQuery();
        /// <summary>
        /// Runs a query against the tables for this database using the data available in the reference objects
        /// </summary>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public virtual string RunDebugQuery(ReportingReferenceObject reportingRefObject)
        {
            string retVal = "";
            // Command object
            SqlCommand cmd = new SqlCommand();
            cmd.Connection = m_SqlConnection;

            // Get SQL query to inject data rom Loader
            cmd.CommandText = reportingRefObject.RunDebugQuery();
            cmd.CommandTimeout = 3000000;
            // Check if the data injection was successful by looking at affected rows
            int affectedRows = 0;
            try
            {
                affectedRows = cmd.ExecuteNonQuery();


                // If the query was NOT an Insert/Delete/Update, then affected rows will be -1. 
                // Execute the query again using correct method to obtain results.
                if (affectedRows < 0)
                {
                    object t = cmd.ExecuteScalar();
                    if (t != null)
                    {
                        retVal = t.ToString();
                    }
                }
                else
                {
                    retVal = affectedRows.ToString();
                }
            }
            catch (Exception exce)
            {
                Console.WriteLine("Error executing query: \n" + exce.Message + "\n" + exce.StackTrace);
                retVal = exce.Message;
            }

            return retVal;
        }
        /// <summary>
        /// Queues a job to be run using the default parameters for that job (specific to that job)
        /// Validates that this job can be run on this server
        /// </summary>
        /// <param name="jobType">Type of job to be run</param>
        /// <returns>Could job be queued</returns>
        public abstract ReportingJob QueueJob(ReportingJobType jobType);
        /// <summary>
        /// Queues a job to be run using the specified parameters for that job (specific to that job)
        /// Validates that this job can be run on this server
        /// </summary>
        /// <param name="jobType">Type of job to be run</param>
        /// <returns>Could job be queued</returns>
        public abstract ReportingJob QueueJob(ReportingJobType jobType, ReportingJobParameters jobParameters);
        /// <summary>
        /// Runs the queued jobs
        /// </summary>
        /// <returns>An array list with the return values with the associated ReportingJob Objects which contain the results of each job</returns>
        public virtual List<ReportingJob> RunJobs()
        {
            ReportingJob temp;
            // Force synchronized access to job list
            lock (JobQueue)
            {
                for (int i = 0; i < JobQueue.Count; i++)
                {
                    temp = JobQueue[i];

                    // Verify that there is no existing Thread executing for this job
                    if (!JobThreads.Contains(temp.JobName))
                    {
                        // Create new thread
                        Thread jobThread = new Thread(RunJob);
                        jobThread.Start((object)i);
                        JobThreads.Add(temp.JobName, jobThread);

                        // Sleep main thread so new threads can begin processing
                        Thread.Sleep(500);
                    }
                }
                // Give a little extra time for jobs to start on remote servers
                Thread.Sleep(500);
            }

            return JobQueue;
        }

        /// <summary>
        /// Sub-function to run each job in a separate Thread.
        /// </summary>
        /// <param name="JobIndex">Reporting Job to be run</param>
        /// <returns></returns>
        protected virtual void RunJob(object JobIndex)
        {
            // Run Through Jobs in sequence
            SqlCommand sqlCmd = new SqlCommand();
            sqlCmd.CommandTimeout = 5000;

            ReportingJob CurrentJob = JobQueue[(int)JobIndex];
            // Force synchronized access to job list
            lock (CurrentJob)
            {
                // Use database connection
                sqlCmd.Connection = m_SqlConnection;

                // Verify that the job is not running already
                if (CurrentJob.HResult != ReportingJobStatus.Running)
                {
                    // Run Job
                    sqlCmd.CommandText = CurrentJob.RunJob();

                    // Reset job status
                    if (CurrentJob.HResult == ReportingJobStatus.Idle)
                    {
                        CurrentJob.StartTime = DateTime.Now;
                        CurrentJob.Completed = false; CurrentJob.Results = "STARTING JOB";
                    }

                    // Each job knows how to execute itself. The database needs
                    // to verify if it's only executing a sproc (like p_daily_processing) to use the command object
                    if (sqlCmd.CommandText.Length > 4)
                    {
                        if (sqlCmd.CommandText.ToUpper().Contains("EXEC"))
                        {
                            // Execute job against database
                            CurrentJob.HResult = ReportingJobStatus.Running;
                            try
                            {
                                sqlCmd.ExecuteNonQuery();
                            }
                            catch (Exception Exce)
                            {
                                // Fail Job and log exception message
                                CurrentJob.HResult = ReportingJobStatus.Failed;
                                CurrentJob.Results = Exce.Message;
                                CurrentJob.RunningTime = TimeSpan.FromDays(0.0f);
                                CurrentJob.Completed = true;
                                sqlCmd = null;
                                return;
                            }
                        }
                    }

                    // Update job status while job is running
                    do
                    {
                        Thread.Sleep(1000);
                        CurrentJob.UpdateStatus();
                    }
                    while (CurrentJob.HResult == ReportingJobStatus.Running);
                    
                }
            }
            sqlCmd = null;
        }

        /// <summary>
        /// Updates the status of the queued jobs. *Note that only jobs that have already been started will be updated*
        /// </summary>
        /// <returns>An array list of the currently queued jobs with their updated status</returns>>        
        public virtual List<ReportingJob> GetCurrentJobStatus()
        {
            // Run through jobs and ping server about job status

            // Force synchronized access to job list
            lock (JobQueue)
            {
                foreach (ReportingJob currentJob in JobQueue)
                {
                    // Only return jobs that are NOT idling
                    if (currentJob.HResult != ReportingJobStatus.Idle)
                    {

                        // Close Threads that are finished
                        if (currentJob.HResult == ReportingJobStatus.Completed ||
                            currentJob.HResult == ReportingJobStatus.Failed)
                        {
                            if (JobThreads.Contains(currentJob.JobName))
                            {
                                // Try to join thread and give 90 second timeout
                                ((Thread)JobThreads[currentJob.JobName]).Join(TimeSpan.FromSeconds(90f));
                                JobThreads.Remove(currentJob.JobName);
                            }
                        }

                    }//If job started
                }//foreach job
            }
            return JobQueue;
        }

        /// <summary>
        /// Stops all jobs currently executing
        /// </summary>
        /// <returns>The database job queue</returns>
        public virtual List<ReportingJob> StopJobs()
        {
            lock (JobQueue)
            {
                foreach (ReportingJob currentJob in JobQueue)
                {
                    // Only return jobs that are NOT idling
                    if (currentJob.HResult != ReportingJobStatus.Idle)
                    {
                        currentJob.StopJob(); // Stop the job
                        if (JobThreads.Contains(currentJob.JobName))
                        {
                            // Try to join thread and give 90 second timeout
                            ((Thread)JobThreads[currentJob.JobName]).Join(TimeSpan.FromSeconds(90f));
                            JobThreads.Remove(currentJob.JobName);
                        }//If jobThread
                    }// If job running
                }//foreach job
            }

            return JobQueue;
        }


        /// <summary>
        /// Inserts a certain data set and returns a reference object to that data set
        /// </summary>
        /// <param name="row"></param>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public abstract string InjectSingleData(ReportingDataLoader data, out ReportingReferenceObject reportingRefObject);
        /// <summary>
        /// Inserts a certain data set and returns a reference object to that data set
        /// </summary>
        /// <param name="table"></param>
        /// <param name="reportingRefObjectContainer"></param>
        /// <returns></returns>
        public abstract string InjectData(ReportingDataLoader data, out ReportingReferenceObjectContainer reportingRefObjectContainer);
        /// <summary>
        /// Inserts a randomly generated reporting data type into that particular database, returns a reference object to that item.
        /// </summary>
        /// <param name="dataType"></param>
        /// <param name="refObjectContainer"></param>
        /// <returns>SQL results of inserting the data</returns>
        public abstract string InjectSingleRandomData(ReportingDataType dataType, out ReportingReferenceObject reportingRefObject);
        /// <summary>
        /// Insters a set of randomly generated data into the database
        /// </summary>
        /// <param name="dataType">Type of data to insert</param>
        /// <param name="count">How many objects to insert</param>
        /// <param name="container">A reference object to this data</param>
        /// <returns>SQL results of inserting that data</returns>
        public abstract string InjectRandomData(ReportingDataType dataType, long count, out ReportingReferenceObjectContainer container);
        /// <summary>
        /// Collects information about the current replication status
        /// </summary>
        /// <returns>A string describing any streams present as well as their status</returns>
        public abstract string ListReplicationStreamsAndStatus();
        /// <summary>
        /// Verifies that data represented within the reference object is present in this database
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObject">Object whose data needs verifying</param>
        /// <returns>Description of what was verified</returns>
        public abstract string Verify(ReportingReferenceObject refObject);
        /// <summary>
        /// Verifies that ALL data represented within the reference object container is present in this database
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObjectContainer">Object whose data needs verifying</param>
        /// <returns>Description fo what was verified</returns>
        public abstract string Verify(ReportingReferenceObjectContainer refObjectContainer);

        /// <summary>
        /// What server you are dealing with
        /// </summary>
        public virtual ReportingMachines ComponentType
        {
            get { return ReportingMachines.Uninitialized; }
        }

        /// <summary>
        /// The name of the server you are dealing with
        /// </summary>
        public virtual string ComponentName
        {
            get { return "Uninitialized"; }
        }

        /// <summary>
        /// API to inject an event
        /// </summary>
        /// <param name="type"></param>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public virtual string InjectEvent(ReportingEventType type, out ReportingReferenceObject reportingRefObject) 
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
        public virtual string InjectNextEvent(ReportingEventType type, ref ReportingReferenceObject reportingRefObject) 
        {
            reportingRefObject = null;
            return "";
        }
        /// <summary>
        /// Gets a performance counter that is an integer
        /// </summary>
        /// <param name="Counter"></param>
        /// <returns></returns>
        public virtual int GetIntPerformanceCounter(string Counter) { return -1; }
        /// <summary>
        /// Gets a performance counter that is a floating point number
        /// </summary>
        /// <param name="Counter"></param>
        /// <returns></returns>
        public virtual float GetFloatPerformanceCounter(string Counter) { return -0.0f; }
    }


    /// <summary>
    /// Main class for reporting test code
    /// </summary>
    public class ReportingCommon
    {

        private static ReportingCommon m_Instance = null;

        /// <summary>
        /// Returns the singleton for this class
        /// </summary>
        public static ReportingCommon Instance
        {
            get
            {
                if (m_Instance == null)
                    m_Instance = new ReportingCommon(false);
                return m_Instance;
            }
        }

        /// <summary>
        /// Clears the current singleton
        /// Should ONLY be done at the beginning of a test group
        /// </summary>
        public static void ClearInstance(bool useTestDatabases)
        {            
            m_Instance = new ReportingCommon(useTestDatabases);
        }

        private ReportingDatabase m_ReportingDB = null;
        /// <summary>
        /// A reference to the reportingDB
        /// </summary>
        public ReportingDatabase ReportingDB
        {
            get
            {
                return m_ReportingDB;
            }
        }

        private ReportingDatabase m_ReportingSSISDB = null;
        /// <summary>
        /// A reference to the SSISDB
        /// </summary>
        public ReportingDatabase ReportingSSISDB
        {
            get
            {
                return m_ReportingSSISDB;
            }
        }

        private ReportingDatabase m_ReportingArchiveDB = null;
        /// <summary>
        /// A reference to the Archive DB
        /// </summary>
        public ReportingDatabase ReportingArchiveDB
        {
            get
            {
                return m_ReportingArchiveDB;
            }
        }

        private ReportingDatabase m_ReportingOLAPDB = null;
        /// <summary>
        /// A reference to the OLAPDB
        /// </summary>
        public ReportingDatabase ReportingOLAPDB
        {
            get
            {
                return m_ReportingOLAPDB;
            }
        }

        private ReportingDatabase m_ReportingIIS = null;
        /// <summary>
        /// A reference to the ReportIIS - Report Service
        /// </summary>
        public ReportingDatabase ReportingIIS
        {
            get
            {
                return m_ReportingIIS;
            }
        }

        private ReportingDatabase m_RealtimeDB = null;
        /// <summary>
        /// A reference to the ReportingRealtime database
        /// </summary>
        public ReportingDatabase RealtimeDB
        {
            get
            {
                return m_RealtimeDB;
            }
        }



        private List<ReportingDatabase> m_FilterDBs = null;
        /// <summary>
        /// A reference to ALL of the filterdbs
        /// </summary>
        public List<ReportingDatabase> FilterDBs
        {
            get
            {
                return m_FilterDBs;
            }
        }

        private List<IReportingComponent> m_Cleansers = null;
        /// <summary>
        /// A reference to ALL of the cleansers
        /// </summary>
        public List<IReportingComponent> Cleansers
        {
            get
            {
                return m_Cleansers;
            }
        }

        /// <summary>
        /// Find the component object (Ex. ReportingDatabase) given an interface name.
        /// </summary>
        /// <param name="iFace">Interface name (Ex. reportingdb)</param>
        /// <returns>A list of all components related to that interface or an empty list if no components were found</returns>
        public List<IReportingComponent> FindObjectByInterface(string iFace)
        {
            List<IReportingComponent> retVal = new List<IReportingComponent>(); // Return list

            if (iFace != null && iFace != string.Empty)
            {
                switch (iFace)
                {
                    case Interface.reportingdb:     // ReportingDB
                        retVal.Add(ReportingDB);
                        break;
                    case Interface.reportssisdb:    // ReportSSISDB
                        retVal.Add(ReportingSSISDB);
                        break;
                    case Interface.rosetta:         // Rosetta
                        retVal.Add(ReportingIIS);
                        break;
                    case Interface.reportarchivedb: // ReportArchiveDB
                        retVal.Add(ReportingArchiveDB);
                        break;
                    case Interface.filterdb:        // FilterDBs
                        foreach (ReportingDatabase t in FilterDBs)
                        {
                            retVal.Add(t);
                        }
                        break;
                    case Interface.cleanser:        // Cleansers
                        retVal = Cleansers;
                        break;
                    default:
                        // No component found
                        break;

                }//switch(iFace)
            }//if(iFace != null)


            return retVal;            
        }// FindObjectbyInterface


        private ReportingCommon(bool useTestDatabases)
        {
            // Temporary object to get interfaces
            string[] szServers; 
            ReportingDatabase filter; // Temp object to initialize filterDbs
         
            // Use Normal Databases
            if (!useTestDatabases)
            {
                // Get ReportingDB Interface            
                szServers = Config.GetServerListByInterface(Interface.reportingdb);
                m_ReportingDB = new ReportingDB();
                ((ReportingDB)m_ReportingDB).ConnectToServer(szServers[0]);

                // Get Olap Interface            
                szServers = Config.GetServerListByInterface(Interface.olapGameUsage);
                m_ReportingOLAPDB = new OLAPDB();
                ((OLAPDB)m_ReportingOLAPDB).ConnectToServer(szServers[0]);

                // Get ReportingSSISDB Interface
                szServers = Config.GetServerListByInterface(Interface.reportssisdb);
                m_ReportingSSISDB = new ReportingSSIS();
                ((ReportingSSIS)m_ReportingSSISDB).ConnectToServer(szServers[0]);

                // Get ReportIIS Interface
                switch(Config.Environment.ToUpper())
                {
                    case "STRESSNET":
                        m_ReportingIIS = new ReportingIIS("https://reports.stress.xboxlive.com/ReportServer/ReportService.asmx");
                        break;
                    case "TESTNET":
                        m_ReportingIIS = new ReportingIIS("https://reports.test.xboxlive.com/ReportServer/ReportService.asmx");
                        break;
                    default:
                        szServers = Config.GetServerListByInterface(Interface.rosetta);
                        m_ReportingIIS = new ReportingIIS("http://" + szServers[0] + "/ReportServer/ReportService.asmx");
                        break;
                }              

                // Get ReportArchiveDB Interface
                szServers = Config.GetServerListByInterface(Interface.reportarchivedb);
                m_ReportingArchiveDB = new ReportingArchiveDatabase();
                ((ReportingArchiveDatabase)m_ReportingArchiveDB).ConnectToServer(szServers[0]);

                // Get RealtimeDB Interface
                try
                {
                    szServers = Config.GetServerListByInterface(Interface.reportrealtimedb);
                    m_RealtimeDB = new ReportRealtimeDB();
                    ((ReportRealtimeDB)m_RealtimeDB).ConnectToServer(szServers[0]);
                }
                catch (Exception)
                {
                    // pedrofv 04/10/2008
                    // REALTIME REPORTING HAS BEEN DEPRECATED FROM PRODUCTION
                }

                // Get FilterDB Interfaces
                szServers = Config.GetServerListByInterface(Interface.filterdb);
                if (szServers.Length > 0)
                {
                    // Initialize Filter list
                    m_FilterDBs = new List<ReportingDatabase>(szServers.Length);
                    for (int i = 0; i < szServers.Length; i++)
                    {
                        filter = new FilterDB();
                        ((FilterDB)filter).ConnectToServer(szServers[i]);
                        m_FilterDBs.Add(filter);
                    }
                }
                
                // Get Cleanser Interfaces
                szServers = Config.GetServerListByInterface(Interface.cleanser);
                if (szServers.Length > 0)
                {
                    // Initialize Cleanser list
                    //*************
                    // TO DO..
                    //*************
                }
            }// If !UseTestDB
            else
            {
                // Use Test Databases
                throw new Exception("Use of test databases is not implemented yet");
            }
        }//ReportingCommon(bool)
    }
}