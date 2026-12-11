using System;
using System.IO;
using System.Text;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Threading;

using Microsoft.AnalysisServices;
using Microsoft.SqlServer.Management.Smo;

using ServerTestFramework.STFLive.Database;
using xonline.common.mgmt;
using xonline.common.config;


namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// OlapJob. From here the SSAS processing jobs will be derived.
    /// </summary>
    public class OlapJob : ReportingJob
    {
        new public static Report Log = new Report("OlapJob");
        
        protected string m_OlapDatabaseName = "UNKNOWN";    // Cube Database Name
        protected string m_ProcessXMLFile = "UNKNOWN";      // Cube XML processing file for OlapAutoBuild

        // Constructor
        public OlapJob()
        {
            // Initialize parameters to default
            m_Parameters = new OlapJobParameters();            
        }
        
        /// <summary>
        /// Run job. If no parameters are set then default job will be executed.
        /// </summary>
        /// <returns></returns>
        public override string RunJob()
        {
            string retVal = "", tempName = "";
            ReportingCommon rcommon = ReportingCommon.Instance;            

            OlapJobParameters temp;
            if((Parameters.UseDefaultJob) || !(Parameters is OlapJobParameters))
            {
                return base.RunJob();
            }
            else
            {
                // Cast parameters
                temp = (OlapJobParameters)m_Parameters;
                
                // Process SSAS database fully
                if (temp.ProcessFull)
                {
                    // Mark as starting
                    m_StartTime = DateTime.Now;
                    m_HResult = ReportingJobStatus.Running;
                    m_Results = "STARTING JOB";
                    m_Completed = false;

                    // Process
                    ((OLAPDB)rcommon.ReportingOLAPDB).SSASServer.Databases.FindByName(m_OlapDatabaseName).Process(ProcessType.ProcessFull);                 
                }
                else // Create a new temporary job to process the cube partially
                {
                    // Get Server Object
                    Microsoft.SqlServer.Management.Smo.Server sqlServer;
                    // Get JobServer
                    Microsoft.SqlServer.Management.Smo.Agent.JobServer jobServer;
                    // Job Object
                    Microsoft.SqlServer.Management.Smo.Agent.Job tempJob;

                    // Connect to that server
                    sqlServer = new Microsoft.SqlServer.Management.Smo.Server(rcommon.ReportingOLAPDB.ComponentName);
                    jobServer = sqlServer.JobServer;
                    
                    // Delete any previous temp jobs
                    tempName = "TestOlapProcessing_" + m_JobName;
                    if(jobServer.Jobs.Contains(tempName))
                    {
                        tempJob = jobServer.Jobs[tempName];
                        tempJob.Drop(); tempJob = null;
                    }

                    // Create Job
                    tempJob = new Microsoft.SqlServer.Management.Smo.Agent.Job(jobServer, tempName);
                    tempJob.Create();
                    
                    // Add Job Step
                    Microsoft.SqlServer.Management.Smo.Agent.JobStep tempStep = new Microsoft.SqlServer.Management.Smo.Agent.JobStep(tempJob, "Run OlapAutoBuild with Test Parameters");
                    // Create Olap processing command
                    tempStep.Command = Config.GetSetting("setup_approot") + "\\Olap\\OlapAutoBuild.exe /verbose:yes /xml:" + 
                            m_ProcessXMLFile + " /from:" + temp.StartDate.ToShortDateString() + 
                            " /to:" + temp.EndDate.ToShortDateString();
                    tempStep.OnSuccessAction = Microsoft.SqlServer.Management.Smo.Agent.StepCompletionAction.QuitWithSuccess;
                    tempStep.OnFailAction = Microsoft.SqlServer.Management.Smo.Agent.StepCompletionAction.QuitWithFailure;
                    tempStep.SubSystem = Microsoft.SqlServer.Management.Smo.Agent.AgentSubSystem.CmdExec;
                                        
                    // Create Step
                    tempStep.Create();
                    tempJob.ApplyToTargetServer(rcommon.ReportingOLAPDB.ComponentName);                                        
                    tempJob.Initialize();
                    jobServer.Refresh();
                                        
                    // Execute the new job
                    tempJob.Start();                  

                    m_HResult = ReportingJobStatus.Running;
                    m_Results = "STARTING JOB";
                    m_StartTime = DateTime.Now;
                    m_Completed = false;                                        
                }

            }//If not default job
            return retVal;
        }//RunJob()

        /// <summary>
        /// Update Olap Job Status
        /// </summary>
        public override void UpdateStatus()
        {
            ReportingCommon rcommon = ReportingCommon.Instance;            

            OlapJobParameters temp;
            if ((Parameters.UseDefaultJob) || !(Parameters is OlapJobParameters))
            {
                base.UpdateStatus();
            }
            else
            {
                // Cast parameters
                temp = (OlapJobParameters)m_Parameters;

                // if Process SSAS database fully
                if (temp.ProcessFull)
                {
                    m_HResult = ReportingJobStatus.Failed;
                    m_Completed = false;
                    // Connect to olap server/db and check state
                    switch (((OLAPDB)rcommon.ReportingOLAPDB).SSASServer.Databases.FindByName(m_OlapDatabaseName).State)
                    {
                        case AnalysisState.Processed:                            
                            m_Results = "Success: Olap Cube has been processed.";
                            m_HResult = ReportingJobStatus.Completed;
                            m_Completed = true;
                            break;

                        case AnalysisState.PartiallyProcessed:                            
                            m_Results ="Olap has been only partially processed.";
                            m_HResult = ReportingJobStatus.Running;
                            break;

                        case AnalysisState.Unprocessed:                            
                            m_Results = "ERROR: Olap has NOT been processed.";
                            m_Completed = true;
                            break;

                        default:                            
                            m_Results = "ERROR: Olap is in unknown state.";                            
                            m_Completed = true;
                            break;
                    }                                                            
                    m_RunningTime = DateTime.Now.Subtract(m_StartTime);
                    
                }
                else// if Process SSAS database partially
                {
                    // Change job name to temporary jobName
                    string tempName = m_JobName;
                    m_JobName = "TestOlapProcessing_" + tempName;
                    base.UpdateStatus();
                    m_JobName = tempName;
                }
            }
        }//UpdateStatus()



        /// <summary>
        /// Parameters for Olap Cube processing jobs
        /// Default settings are for regular job to run
        /// </summary>
        public class OlapJobParameters : ReportingJobParameters
        {                        
            private DateTime m_StartDate;   // SSAS Processing Start Date
            public DateTime StartDate
            {
                get
                {
                    return m_StartDate;
                }
                set
                {
                    // Assign the Start Date ** Note that we don't check for valid date to allow
                    // invalid dates for negative test cases
                    m_StartDate = value;
                }
            }            

            private DateTime m_EndDate;     // SSAS Processing End Date
            public DateTime EndDate
            {
                get
                {
                    return m_EndDate;
                }
                set
                {
                    // Assign the End Date ** Note that we don't check for valid date to allow
                    // invalid dates for negative test cases
                    m_EndDate = value;
                }
            }

            // Set flag to use default job
            public override bool UseDefaultJob
            {
                get
                {
                    return m_UseDefaultJob;
                }
                set
                {
                    m_UseDefaultJob = value;
                }
            }
            // Process SSAS Cube fully
            public bool ProcessFull;

            // Constructor
            public OlapJobParameters()
            {                
                ProcessFull = false;
                m_UseDefaultJob = true;
            }



        }//class OlapJobParameters




    }//class OlapJob

    /// <summary>
    /// OlapFullProcessGameUsageJob
    /// </summary>
    public class OlapFullProcessGameUsageJob : OlapJob
    {
        private Microsoft.AnalysisServices.Server _olapServer;
        private Microsoft.AnalysisServices.Database _olapDb;
    
        public OlapFullProcessGameUsageJob()
        {
            _olapServer = new Microsoft.AnalysisServices.Server();
            _olapDb = new Microsoft.AnalysisServices.Database();
        }


        public override string RunJob()
        {
            return base.RunJob();
        }        

        public bool Run()
        {
            bool bReturn = false;
            string[] szOlapServers;
            IInterfaceInfo iiInfo;

            // Connect to olap server/db
            szOlapServers = Global.XEnv.GetServerListByInterface(Interface.olapGameUsage);
            iiInfo = Config.GetInterface( szOlapServers[0], Interface.olapGameUsage );

            _olapServer.Connect(szOlapServers[0]);
            _olapDb = _olapServer.Databases.FindByName(iiInfo.DBName);
            if (_olapDb == null)
            {
                throw new Exception("Unable to connect to OLAP database " + iiInfo.DBName + " on " + szOlapServers[0]);
            }

            // Run full process
            Log.Info("Olap full processing started.");
            _olapDb.Process(ProcessType.ProcessFull);
            Log.Info("Olap full processing ended.");

            switch(_olapDb.State)
            {
                case AnalysisState.Processed:
                    bReturn = true;
                    Log.Info("Olap has been processed.");
                    break;

                case AnalysisState.PartiallyProcessed:
                    bReturn = false;
                    Log.Warn("Olap has been olny partially processed.");
                    break;

                case AnalysisState.Unprocessed:
                    bReturn = false;
                    Log.Warn("Olap has NOT been processed.");
                    break;
                    
                default:
                    bReturn = false;
                    Log.Warn("Olap is in unknown state.");
                    break;
                    
            }

            return bReturn;
        }

    }

        
}
