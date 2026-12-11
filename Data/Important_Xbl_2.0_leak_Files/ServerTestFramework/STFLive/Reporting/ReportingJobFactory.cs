using System;
using System.Collections;
using System.Collections.Generic;

namespace ServerTestFramework.STFLive.Reporting
{
    public enum ReportingJobType
    {
        ReportingDB_GameUsageDaily,
        ReportingDB_ArgoUsageDaily,
        ReportingDB_PurgeFact,
        SSIS_Secondary,
        SSIS_Daily,
        FilterDB_Purge,
        OlapDB_SSASAchievementsDaily,
        OlapDB_SSASGameUsageDaily,
        OlapDB_SSASCruxUsageDaily,
        OlapDB_SSASCDBCruxUsageDaily,
        OlapDB_SSASVideoCubeDaily,
        OlapCubeGeneration,
        ReportingDB_DropArchivedFact,
        WMIS_Download,
        SSIS_Realtime,
        SSIS_Purchase,
        SSIS_Music,
        SSIS_Video,
        SSIS_Accounts,
        SSIS_Offers,
        ReportArchiveDB_TransferFactData,
        ReportArchiveDB_UpdateFilegroups,
        RealtimeDB_RealtimeProcessing,
        RealtimeDB_PurgeFact,
        SCGImportFeed_SSIS,
        SCGExport_SSIS,
        CIQ_Datafeed,
        SSIS_CdbVideoProcessing


        //TODO: Add more job types
    }

    /// <summary>
    /// Placeholder class, you cast from this class to your expected job parameters.
    /// </summary>
    public abstract class ReportingJobParameters
    {
        protected bool m_UseDefaultJob = true;  // True to run the default job from SQL Server Agent
        public virtual bool UseDefaultJob
        {
            get { return m_UseDefaultJob; }
            set { m_UseDefaultJob = value; }
        }   

        // Base function to compare if parameters are equal
        public virtual bool Equals(ReportingJobParameters param)
        {
            if (param.GetType() == this.GetType())
            {
                return true;
            }
            return false;
        }
    }

    public class ReportingJobFactory
    {
        /// <summary>
        /// Create a singleton class
        /// </summary>
        private static ReportingJobFactory m_Instance = null;

        /// <summary>
        /// Contains all reporting jobs in this test run
        /// </summary>
        private List<ReportingJob> m_ReportingJobs;


        /// <summary>
        /// Constructor
        /// The class is a singleton because it serves as a central datastore for all jobs in a test run
        /// </summary>
        private ReportingJobFactory()
        {
            
        }

        /// <summary>
        /// Returns the singleton for this class
        /// </summary>
        public static ReportingJobFactory Instance
        {
            get
            {
                if (m_Instance == null)
                {
                    m_Instance = new ReportingJobFactory();
                }
                return m_Instance;
            }
        }

        /// <summary>
        /// Clears the current singleton        
        /// </summary>
        public static void ClearInstance()
        {
            m_Instance = null;
            m_Instance = new ReportingJobFactory();
        }


        /// <summary>
        /// Factory method
        /// </summary>
        /// <param name="reportingJobType"></param>
        /// <param name="reportingJobParams"></param>
        /// <returns></returns>
        public ReportingJob CreateReportingJob(ReportingJobType reportingJobType, ReportingJobParameters reportingJobParams)
        {
            ReportingJob retVal = null;
            lock (m_Instance)   // Restrict access to Job Factory instance
            {
                if (m_ReportingJobs == null)
                {
                    // Initialize list if needed
                    m_ReportingJobs = new List<ReportingJob>();
                }

                switch (reportingJobType)
                {
                    case ReportingJobType.ReportingDB_GameUsageDaily:       // Game Usage Daily Processing
                        retVal = new DailyProcessing_GameUsage(reportingJobParams);
                        break;

                    case ReportingJobType.ReportingDB_ArgoUsageDaily:       // Crux Daily Processing
                        retVal = new DailyProcessing_Crux(reportingJobParams);
                        break;

                    case ReportingJobType.OlapDB_SSASAchievementsDaily:     // DAILY OLAP ACHIEVEMENTS CUBE PROCESSING            
                        retVal = new DailySSAS_AchievementsProcessing(reportingJobParams);
                        break;

                    case ReportingJobType.OlapDB_SSASGameUsageDaily:        // DAILY OLAP GAMEUSAGE CUBE PROCESSING
                        retVal = new DailySSAS_GameUsageProcessing(reportingJobParams);
                        break;

                    case ReportingJobType.OlapDB_SSASCDBCruxUsageDaily:        // DAILY OLAP CDB CRUX USAGE CUBE PROCESSING
                        retVal = new DailySSAS_CDBCruxUsageProcessing(reportingJobParams);
                        break;

                    case ReportingJobType.OlapDB_SSASCruxUsageDaily:        // DAILY OLAP CRUXUSAGE CUBE PROCESSING
                        retVal = new DailySSAS_CruxUsageProcessing(reportingJobParams);
                        break;

                    case ReportingJobType.OlapDB_SSASVideoCubeDaily:        // DAILY OLAP VIDEO CUBE USAGE CUBE PROCESSING
                        retVal = new DailySSAS_VideoCubeProcessing(reportingJobParams);
                        break;

                    case ReportingJobType.ReportingDB_PurgeFact:            // Purge ReportingDB Fact tables
                        retVal = new ReportingDB_PurgeFactTables(reportingJobParams);
                        break;

                    case ReportingJobType.ReportingDB_DropArchivedFact:     // Drop ReportingDB Archived tables
                        retVal = new ReportingDB_DropArchivedFacts(reportingJobParams);
                        break;

                    case ReportingJobType.SSIS_Secondary:                   // Secondary UODB SSIS 
                        retVal = new UODB_Secondary_SSIS(reportingJobParams);
                        break;

                    case ReportingJobType.SSIS_Daily:                       // Daily UODB SSIS
                        retVal = new UODB_Primary_SSIS(reportingJobParams);
                        break;

                    case ReportingJobType.FilterDB_Purge:                   // Purge FilterDB Tables
                        retVal = new FilterDB_PurgeFactTables(reportingJobParams);
                        break;

                    case ReportingJobType.WMIS_Download:                    // WMIS Download job
                        retVal = new WMIS_Download(reportingJobParams);
                        break;

                    case ReportingJobType.SSIS_Realtime:                    // Realtime UODB SSIS
                        retVal = new UODB_Realtime_SSIS(reportingJobParams);
                        break;

                    case ReportingJobType.SSIS_Purchase:                       // Purchase UODB SSIS
                        retVal = new UODB_Purchase_SSIS(reportingJobParams);
                        break;

                    case ReportingJobType.SSIS_Music:                       // Music UODB SSIS
                        retVal = new UODB_Music_SSIS(reportingJobParams);
                        break;

                    case ReportingJobType.SSIS_Video:                       // Video UODB SSIS
                        retVal = new UODB_Video_SSIS(reportingJobParams);
                        break;

                    case ReportingJobType.SSIS_Accounts:                     // UODB Accounts SSIS
                        retVal = new UODB_Accounts_SSIS(reportingJobParams);
                        break;

                    case ReportingJobType.SSIS_Offers:                       // UODB Offers SSIS
                        retVal = new UODB_Offers_SSIS(reportingJobParams);
                        break;

                    case ReportingJobType.ReportArchiveDB_TransferFactData: // ArchiveDB Transfer Fact Data
                        retVal = new ReportArchiveDB_TransferFactData(reportingJobParams);
                        break;

                    case ReportingJobType.ReportArchiveDB_UpdateFilegroups: // ArchiveDB Update Filegroups
                        retVal = new ReportArchiveDB_UpdateFilegroups(reportingJobParams);
                        break;

                    case ReportingJobType.RealtimeDB_PurgeFact:             // ReportRealtimeDB - Purge Fact Tables
                        retVal = new RealtimeDB_PurgeFactTables(reportingJobParams);
                        break;

                    case ReportingJobType.RealtimeDB_RealtimeProcessing:    // ReportRealtimeDB - Realtime Processing
                        retVal = new RealtimeDB_RealtimeProcessing(reportingJobParams);
                        break;

                    case ReportingJobType.OlapCubeGeneration:               // Olap cubes Partitions creation tool job
                        retVal = new OlapCubeGeneration(reportingJobParams);
                        break;

                    case ReportingJobType.CIQ_Datafeed:                     // CIQ Job
                        retVal = new CIQDatafeed(reportingJobParams);
                        break;

                    case ReportingJobType.SCGImportFeed_SSIS:               // SCG Import job into SSISDB
                        retVal = new SCGImportFeed_SSIS(reportingJobParams);
                        break;
                    
                    case ReportingJobType.SCGExport_SSIS:                   // ReportingDB SCG Data Export SSIS Job
                        retVal = new SCGExport_SSIS(reportingJobParams);
                        break;
                    case  ReportingJobType.SSIS_CdbVideoProcessing:
                        retVal = new CdbVideoProcessing_SSIS(reportingJobParams); // SSIS Cdb_VideoProcessing job
                        break;

                    default:
                        throw new Exception("Reporting job type not supported");
                }// switch
                m_ReportingJobs.Add(retVal);
            }
            return retVal;
        }


    }

}
