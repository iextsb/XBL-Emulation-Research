
using System;
using System.Collections.Specialized;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This is the Game Usage Daily Processing job
    /// </summary>
    public class DailyProcessing_GameUsage : ReportingJob
    {        

        /// <summary>
        /// Default Constructor
        /// </summary>
        public DailyProcessing_GameUsage()
        {
            Initialize(null);
        }
        
        /// <summary>
        /// Reporting Constructor with Job Parameters
        /// </summary>
        public DailyProcessing_GameUsage(ReportingJobParameters reportingJobParams)
        {
            Initialize(reportingJobParams);
        }

        /// <summary>
        /// Initialize Job with parameters if provided
        /// </summary>
        /// <param name="reportingJobParams">Job Parameters</param>
        private void Initialize(ReportingJobParameters reportingJobParams)
        {
            m_JobName = @"Daily Processing";
            m_JobSteps = new NameValueCollection(1);
            m_JobType = ReportingJobType.ReportingDB_GameUsageDaily;
            // Set Default Values
            m_Completed = false;
            m_HResult = ReportingJobStatus.Idle;
            m_Results = @"Job not executed yet";
            m_ServerName = ReportingCommon.Instance.ReportingDB.ComponentName;
            
            if (reportingJobParams != null)
            {
                m_Parameters = reportingJobParams;
            }
        }

        /// <summary>
        /// Execute the job. If the job contains a valid parameter object then it will create
        /// the SQL to run the stored procedure for Game Usage Daily Processing
        /// </summary>
        /// <returns></returns>
        public override string RunJob()
        {            
            string retVal = "";

            // Check for parameters
            if (m_Parameters != null)
            {
                // Verify parameter is valid for this job
                if (m_Parameters is DailyProcessing_GameUsage_Params)
                {
                    DailyProcessing_GameUsage_Params temp = (DailyProcessing_GameUsage_Params)m_Parameters;
                    // Check for the Flag for default job execution
                    if (!temp.UseDefaultJob)
                    {
                        // Construct the query
                        return retVal = "exec p_Daily_Processing '" + temp.StartDate.ToShortDateString() + "', '" +
                            temp.EndDate.ToShortDateString() + "', " + temp.Wait_FDB + ", " + temp.Wait_UODB + ", " +
                            temp.Add_Missing_Dim_Data + ", " + temp.Force_Run + ", " + temp.Remove_Invalid_Facts;
                    }
                }
            }                                  

            return base.RunJob();
        }

        /// <summary>
        /// Update Job status
        /// </summary>
        public override void UpdateStatus()
        {
            // Use base object update method if flagged
            if (Parameters.UseDefaultJob)
            {
                base.UpdateStatus();
            }
            else
            {
                
                SqlDataReader reader = null; DateTime tempDt; 
                SqlCommand sqlCmd = new SqlCommand();
                
                ReportingCommon rcommon = ReportingCommon.Instance;

                // Update job status through SQL Queries
                string vc_Area = "GameUsage"; int tempIDate = 0;
                tempDt = ((DailyProcessing_GameUsage_Params)m_Parameters).StartDate;

                tempIDate = tempDt.Year * 10000 + tempDt.Month * 100 + tempDt.Day;
                // Construct the sql string to verify job execution status
                
                sqlCmd.Connection = new SqlConnection("server=" + rcommon.ReportingDB.ComponentName + ";database=" + rcommon.ReportingDB.DatabaseName +  ";Integrated Security=SSPI");
                sqlCmd.Connection.Open();
                sqlCmd.CommandText = "Select * from t_daily_processing_component_status where i_Date = " +
                   tempIDate.ToString() + " AND vc_area = '" + vc_Area + "' AND vc_component = 'ALL'";

                try
                {
                    // Execute sql against Reporting database
                    reader = sqlCmd.ExecuteReader();
                    while (reader.Read() && reader.HasRows)
                    {
                        // Verify if the job completed successfully
                        // RUN STATUS 2 = SUCCESS, 0 = FAILED
                        if (reader.GetBoolean(reader.GetOrdinal("b_executed")) == true)
                        {
                            m_Completed = true;
                            if (reader.GetBoolean(reader.GetOrdinal("b_success")) == true)
                            {
                                m_HResult = ReportingJobStatus.Completed;
                                m_Results = "JOB COMPLETED SUCCESSFULLY";
                            }
                            else
                            {
                                m_HResult = ReportingJobStatus.Failed;
                                m_Results = "DAILY PROCESSING FAILED";
                            }
                            m_StartTime = (DateTime)reader.GetValue(reader.GetOrdinal("dt_start"));
                            m_RunningTime = (TimeSpan)((DateTime)reader.GetValue(reader.GetOrdinal("dt_end")) - m_StartTime);
                        }
                        else
                        {
                            m_RunningTime = DateTime.Now.Subtract(m_StartTime);
                        }

                    }// while reader.Read
                }
                catch (Exception Exce)
                {
                    // Fail Job and log exception message
                    m_HResult = ReportingJobStatus.Failed;
                    m_Results = Exce.Message;
                    m_RunningTime = TimeSpan.FromDays(0.0f);
                    Completed = true;
                }
                reader.Close();
                sqlCmd.Connection.Close();         
            }// If not default job         
        }//UpdateStatus()




       

        /// <summary>
        /// Job parameters specific to this job
        /// </summary>
        public class DailyProcessing_GameUsage_Params : ReportingJobParameters
        {            
            private DateTime m_StartDate;   // Daily Processing Start Date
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

            private DateTime m_EndDate;     // Daily Processing End Date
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

            public int Wait_FDB = 1;                    // Wait for FilterDB replication in minutes
            public int Wait_UODB = 1;                   // Wait for UODB replication in minutes
            public short Add_Missing_Dim_Data=0;        // True to add any missing Dim Data during Prescan
            public short Force_Run=0;                   // True to bypass any date checks. NOTE: There must be an entry in v_fdb_time in order for Transfer data to work
            public short Remove_Invalid_Facts = 0;      // True to remove invalid facts during Prescan

            public DailyProcessing_GameUsage_Params()
            {
                m_StartDate = new DateTime();
                m_StartDate = DateTime.Now;
                m_EndDate = new DateTime();
                m_EndDate = DateTime.Now.AddDays(1);                
            }

            // Specify a function to determine equal job parameters
            public override bool Equals(ReportingJobParameters obj)
            {
                bool equal = false;
                DailyProcessing_GameUsage_Params temp;
                // Check if is the same param type
                if (obj is DailyProcessing_GameUsage_Params)
                {
                    temp = (DailyProcessing_GameUsage_Params)obj;
                    // Check if main parameter values match
                    if ((m_StartDate.ToShortDateString() == temp.StartDate.ToShortDateString()) &&
                        (m_EndDate.ToShortDateString() == temp.EndDate.ToShortDateString()))
                    {
                        equal = true;
                    }
                }
                return equal;
            }
        }
    }
   
}