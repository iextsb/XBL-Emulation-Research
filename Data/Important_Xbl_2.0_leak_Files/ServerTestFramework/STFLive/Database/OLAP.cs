//
//  OLAP DB Common Code
//

using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlTypes;
using System.Data.SqlClient;
using System.Runtime.InteropServices;
using Microsoft.AnalysisServices;
using Microsoft.AnalysisServices.AdomdClient;   // ADOMD SSAS client

using ServerTestFramework.STFLive.Reporting;


namespace ServerTestFramework.STFLive.Database
{
    [ComVisible(false)]
    public class OLAPDB : ReportingDatabase
    {


        // OLAP related databases have 2 connections, 1 for SSAS and 1 for SQL
        protected OleDbConnection m_OleConnection;      // Ole connection for SSAS
        protected Microsoft.AnalysisServices.Server m_SSASServer;   // Analysis Services Server object
        protected string m_ServerName;

        // ADOMD SSAS Connection
        protected AdomdConnection m_AdoSSASConn;


        public OLAPDB()
        {
            JobQueue = new List<ReportingJob>(10);
            JobThreads = new Hashtable(10);
        }

        ~OLAPDB()
        {
            Close();
        }

        public void ConnectToServer(string serverName)
        {
            // BUGBUG: Is olaprdbtest the appropriate default olap to use?
            this.ConnectToServer(serverName, m_DatabaseName);
        }

        // BUGBUG: Probably should be an enum rather than a string (to reduce the chance that we'll have a bug
        // trying to connect to a non-existant DB when we switch environments)
        public void ConnectToServer(string serverName, string database)
        {
            m_ServerName = serverName;
            m_DatabaseName = database;
            // Open SQL connection to msdb directly since we need this for jobs and there are no SQL databases in Olap Server
            m_SqlConnection = new SqlConnection("server=" + serverName + ";database=msdb;Integrated Security=SSPI");
            m_SqlConnection.Open();
            // Open OLE connection for Olap
            m_OleConnection = new OleDbConnection("Provider=msolap;Data Source=" + serverName + ";Initial Catalog=" + database + ";Integrated Security=SSPI");            
            m_OleConnection.Open();
            // Open SSAS object connection
            m_SSASServer = new Microsoft.AnalysisServices.Server();
            m_SSASServer.Connect(serverName);

            // Open ADOMD SSAS Connection
            m_AdoSSASConn = new AdomdConnection("data source=" + serverName + "; initial catalog=" + database + " ;Integrated Security=SSPI");
            m_AdoSSASConn.Open();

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
            // m_OleConnection could be null
            if (m_OleConnection != null && m_OleConnection.State != ConnectionState.Closed)
            {
                try
                {
                    m_OleConnection.Close();
                }
                catch
                {
                    // do nothing here
                }
                finally
                {
                    m_OleConnection = null;
                }
            }
            // m_SSASServer could be null
            if (m_SSASServer != null && m_SSASServer.GetConnectionState(false) != ConnectionState.Closed)
            {
                try
                {
                    m_SSASServer.Disconnect();
                }
                catch
                {
                    // nothing
                }
                finally
                {
                    m_SSASServer = null;
                }
            }

            // m_ADoMDSSAS could be null
            if (m_AdoSSASConn != null && m_AdoSSASConn.State != ConnectionState.Closed)
            {
                try
                {
                    m_AdoSSASConn.Close(true);
                }
                catch
                {   // nothing
                }
                finally
                {
                    m_AdoSSASConn = null;
                }
            }


            CloseJobQueueThreads();
        }

        protected SqlConnection SQLConnection
        {
            get { return m_SqlConnection; }
        }

        public System.Data.ConnectionState SQLConnectionState
        {
            get { return m_SqlConnection.State; }
        }

        protected OleDbConnection OlapConnection
        {
            get { return m_OleConnection; }
        }

        public System.Data.ConnectionState OlapConnectionState
        {
            get { return m_OleConnection.State; }
        }

        // ****
        // BUGBUG: This should be changed back to protected once there is an Event created
        // to process an Olap database fully
        // ****
        public Microsoft.AnalysisServices.Server SSASServer
        {
            get { return m_SSASServer; }
        }

        /// <summary>
        /// What type server you are dealing with
        /// </summary>
        public override ReportingMachines ComponentType
        {
            get
            {
                return ReportingMachines.OLAP;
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
            reportingRefObject = null;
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


        private string m_DatabaseName = "olaprdb";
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
        /// Runs a query against the database (all tables).  Returns data for small tables (less than 20 rows), returns counts for all other tables
        /// </summary>
        /// <returns>Query Results</returns>
        public override string RunDebugQuery(ReportingReferenceObject reportingRefObject)
        {
            // TODO: Implement me *IF NEEDED*
            return base.RunDebugQuery(reportingRefObject);
        }

        /// <summary>
        /// Runs a query against the OLAP database using ADOMD and returns the query result in resultDataObject
        /// </summary>
        /// <param name="reportingRefObject">RefObject containing the OLAP query to execute</param>
        /// <param name="resultDataObject">Dat object with query results</param>
        /// <returns>Query results in a string</returns>
        public virtual string RunDebugQuery(ReportingReferenceObject reportingRefObject, out ReportingData resultDataObject)
        {
            // Initialize object
            ReportingReferenceObjectFactory factory = ReportingReferenceObjectFactory.Instance;
            resultDataObject = (ReportingData)factory.CreateDataObject(ReportingDataType.OlapGenericData);
           
            // Declare command object to execute SSAS query
            AdomdCommand cmd = new AdomdCommand(reportingRefObject.RunDebugQuery(), m_AdoSSASConn);


            // Execute Command
            object queryResult = cmd.Execute();
            if (queryResult != null)
            {
                // Check the kind of result returned
                if (queryResult is AdomdDataReader)
                {
                    // ADO reader returned
                    AdomdDataReader reader = (AdomdDataReader)queryResult;

                    reader.Close();
                    reader = null;
                }
                else
                {
                    // CellSet returned
                    CellSet reader = (CellSet)queryResult;

                    // Extract first value into 'out' parameter
                    resultDataObject.DataType = ReportingData.InternalDataType.RawData;
                    resultDataObject.RawData = reader.Cells[0].Value;
                }
            }// if restul != null

            cmd = null;

            return "";
        }


        /// <summary>
        /// Runs an Olap query against this database using the data available in the reference objects
        /// </summary>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public string RunDebugOlapQuery(ReportingReferenceObject reportingRefObject)
        {
            Hashtable queries; 
            string[] query; string returnQuery="";
            Hashtable dataList; DataSet theData;
            //OleDbDataReader reader = null;
            //object[] rawData;
            OleDbDataAdapter adapter = null;
            
            if (m_OleConnection == null)
            {
                // No valid Connection
                throw new Exception("Error: Invalid connection to OLAPDB");
            }        

            // Create a new command
            OleDbCommand cmd = new OleDbCommand();

            // Assign the connection to the command
            cmd.Connection = m_OleConnection;

            try
            {                                
                // Set Timeout
                cmd.CommandTimeout = 300000; // 5 MINUTES WAIT LIMIT

                // Check connection state
                if (m_OleConnection.State != ConnectionState.Open)
                {
                    // Open connection
                    m_OleConnection.Open();
                }
                                

                // Get queries from object
                queries = ((OlapReportData)reportingRefObject).Queries;

                // Initialize result raw data list
                dataList = new Hashtable(queries.Count);

                // Initialize adapter
                adapter = new OleDbDataAdapter();

                for (int i = 0; i < queries.Count; i++)
                {                                      
                    
                    // Assign a query to the commandtext
                    query = (string[])queries[i];
                    
                    cmd.CommandText = query[2];
                    
                    //******
                    // USING DATASETS
                    //******
                    theData = new DataSet(query[0] + query[1]);
                    adapter.SelectCommand = cmd;
                    adapter.Fill(theData);
                    dataList.Add(query[0] + query[1], theData);


                    //******
                    // USING DATA READERS
                    //******
                    //// Execute query
                    //reader = cmd.ExecuteReader();                    
                    //// Read data and populate Raw Data object
                    //while (reader.Read())
                    //{
                    //    rawData = new object[reader.FieldCount];
                    //    reader.GetValues(rawData);
                    //    dataList.Add(query[0] + query[1] + "|" + reader.FieldCount, rawData);
                    //}
                    //reader.Close();
                }
                // Store the Raw Data
                ((OlapReportData)reportingRefObject).RawData = dataList;

            }
            catch (Exception e)
            {
                //OLAP returns "Object reference not set" for invalid parameters.
                //In this case return null for query string 
                string msg = e.ToString();
                if (msg.Contains("Object reference not set"))
                {
                    throw new Exception("*ERROR* Check parameters in OLAP query; " + e.Message);
                }               
                else
                {
                    throw new Exception(e.Message);
                }
            }          
            return returnQuery;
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
                case ReportingJobType.OlapDB_SSASAchievementsDaily: // Daily Achievement SSAS processing job
                    defaultJobParams = new DailySSAS_AchievementsProcessing.DailySSAS_AchievementProcessing_Params();
                    break;
                case ReportingJobType.OlapDB_SSASGameUsageDaily:    // Daily Game Usage SSAS processing job
                    defaultJobParams = new DailySSAS_GameUsageProcessing.DailySSAS_GameUsageProcessing_Params();
                    break;
                case ReportingJobType.OlapDB_SSASCruxUsageDaily:     // Daily Crux Usage SSAS processing job
                    defaultJobParams = new DailySSAS_CruxUsageProcessing.DailySSAS_CruxUsageProcessing_Params();
                    break;
                case ReportingJobType.OlapDB_SSASCDBCruxUsageDaily:     // Daily CDB Crux Usage SSAS processing job
                    defaultJobParams = new DailySSAS_CDBCruxUsageProcessing.DailySSAS_CDBCruxUsageProcessing_Params();
                    break;
                case ReportingJobType.OlapDB_SSASVideoCubeDaily:        // DAILY OLAP VIDEO CUBE processing job
                    defaultJobParams = new DailySSAS_VideoCubeProcessing.DailySSAS_VideoCubeProcessing_Params();
                    break;
                case ReportingJobType.OlapCubeGeneration:            // OlapCubeGeneration - Cube Partition creation job
                    defaultJobParams = new OlapCubeGeneration.OlapCubeGeneration_Params();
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
            ReportingJob retVal = null; bool jobExists = false;
            
            // Get job factory instance
            ReportingJobFactory jobFactory = ReportingJobFactory.Instance;
            
            // Validate job type for this server            
            switch (jobType)
            {
                // Create job through factory
                case ReportingJobType.OlapDB_SSASAchievementsDaily: // Daily Achievement SSAS processing job
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.OlapDB_SSASGameUsageDaily:    // Daily Game Usage SSAS processing job
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.OlapDB_SSASCruxUsageDaily:     // Daily Crux Usage SSAS processing job
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.OlapDB_SSASCDBCruxUsageDaily:     // Daily CDB Crux Usage SSAS processing job
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.OlapDB_SSASVideoCubeDaily:        // DAILY OLAP VIDEO CUBE USAGE CUBE PROCESSING
                    retVal = jobFactory.CreateReportingJob(jobType, jobParameters);
                    break;
                case ReportingJobType.OlapCubeGeneration:            // OlapCubeGeneration - Cube Partition creation job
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
            // TODO: Define loader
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
            StringBuilder retVal = new StringBuilder("");
            List<string> warnErrors;

            // Check verification type
            if (refObject is Verify_OlapMeasureDimension)
            {
                // Store current Olap database connected to
                string tempDB = m_DatabaseName;
                if(m_DatabaseName != ((Verify_OlapMeasureDimension)refObject).OlapDatabase)
                {
                    m_DatabaseName = ((Verify_OlapMeasureDimension)refObject).OlapDatabase;

                    // Change connection to verification object
                    m_AdoSSASConn.Close();
                    try
                    {
                        m_AdoSSASConn.ConnectionString = "data source=" + ComponentName + "; initial catalog=" + m_DatabaseName + " ;Integrated Security=SSPI";
                        m_AdoSSASConn.Open();
                    }
                    catch (Exception exce)
                    {
                        m_DatabaseName = tempDB;
                        m_AdoSSASConn.ConnectionString = "data source=" + ComponentName + "; initial catalog=" + m_DatabaseName + " ;Integrated Security=SSPI";
                        m_AdoSSASConn.Open();
                        ((ReportingVerification)refObject).HResult = -1;
                        return exce.Message;
                    }
                }//If databaseName = OlapDatabase

                // If verification fails, then mark refObject as failed and return errors/warnings
                if (!VerifyMeasureVSDimension(((Verify_OlapMeasureDimension)refObject).OlapDatabase,
                    ((Verify_OlapMeasureDimension)refObject).Cube,
                    ((Verify_OlapMeasureDimension)refObject).Measure,
                    ((Verify_OlapMeasureDimension)refObject).Dimension,
                    ((Verify_OlapMeasureDimension)refObject).TestOLAPValue,
                    ((Verify_OlapMeasureDimension)refObject).TestSQLValue,
                    ((Verify_OlapMeasureDimension)refObject).TestDate,
                    out warnErrors))
                {
                    ((ReportingVerification)refObject).HResult = -1;
                }
                else
                {
                    // Success
                    ((ReportingVerification)refObject).HResult = 1;
                }
                // Compile all errors/warnings into a string
                foreach (string s in warnErrors)
                {
                    retVal.AppendLine(s);
                }
                ((ReportingVerification)refObject).Completed = true;

                // Revert to previous connection
                if (m_DatabaseName != tempDB)
                {
                    // Change connection to verification object
                    m_AdoSSASConn.Close();
                    try
                    {
                        m_DatabaseName = tempDB;
                        m_AdoSSASConn.ConnectionString = "data source=" + ComponentName + "; initial catalog=" + m_DatabaseName + " ;Integrated Security=SSPI";
                        m_AdoSSASConn.Open();
                    }
                    catch (Exception exce)
                    {
                        ((ReportingVerification)refObject).HResult = -1;
                        return "Error restoring original Olap connection: \n" + exce.Message;
                    }
                }
            }//MeasureDimension verification
            else
            {
                // Insert code for other Verification types here...
                // ...


            }
            return retVal.ToString();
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



        protected virtual bool VerifyMeasureVSDimension(string DatabaseName, string CubeName, string MeasureName, string DimensionName, string TestOLAPValue,
            string TestSQLValue, DateRange TestDate, out List<string> WarnErrors)
        {
            bool retVal = true;
           
            // Init error/warning list
            WarnErrors = new List<string>();
            
            DateTime m_TestDate = DateTime.Now.AddDays(-1f); // By default, test for yesterday's date

            Microsoft.AnalysisServices.Database olapDB; // Database
            Microsoft.AnalysisServices.Cube olapCube;   // Cube

            // Query lists
            List<string> OlapQueries, SQLQueries;
            string tempOlapResult = "", tempSQLResult = "";

            // Create SSAS Server object and open connection
            Microsoft.AnalysisServices.Server olapServer = new Microsoft.AnalysisServices.Server();
            try
            {
                olapServer.Connect(ComponentName);
            }
            catch (Microsoft.AnalysisServices.ConnectionException exce)
            {
                WarnErrors.Add("Unable to open Analysis Services connection to :" + ComponentName + "\n" + exce.Message);
                olapServer.Disconnect(true);
                olapServer = null;
                return false;
            }

            // Find database by name
            olapDB = olapServer.Databases.FindByName(DatabaseName);
            olapCube = olapDB.Cubes.GetByName(CubeName);

            // Browse through all measuregroups in the Cube
            for (int measuregroup = 0; measuregroup < olapCube.MeasureGroups.Count; measuregroup++)
            {
              
                // Create Olap & SQL queries
                ConstructQueries(olapCube.MeasureGroups[measuregroup], MeasureName, DimensionName, TestOLAPValue, TestSQLValue, TestDate, out SQLQueries, out OlapQueries);

                // Loop through and execute queries
                for (int testCase = 0; (testCase < OlapQueries.Count) && (testCase < SQLQueries.Count); testCase++)
                {

                    // First check if any of the queries have a 'NO_VALUE_FOUND' string
                    if ((OlapQueries[testCase].Contains("NO_VALUE_FOUND")) || (SQLQueries[testCase].Contains("NO_VALUE_FOUND")))
                    {
                        // One of the queries doesn't have a test value
                        WarnErrors.Add("WARNING: Could not complete test for Measuregroup: " + olapCube.MeasureGroups[measuregroup].Name + ".\n\t" +
                            "Olap query: " + OlapQueries[testCase] + "\n\tSQL query: " + SQLQueries[testCase]);
                        retVal = false;
                    }
                    else
                    {
                        //Execute queries
                        if (!ExecuteQueries(OlapQueries[testCase], SQLQueries[testCase], out tempOlapResult, out tempSQLResult))
                        {
                            retVal = false;
                            WarnErrors.Add(tempOlapResult); WarnErrors.Add(tempSQLResult);
                        }
                        else
                        {

                            // Compare query results
                            if (!CompareResults(tempOlapResult, tempSQLResult))
                            {
                                //// Mark it as failed
                                WarnErrors.Add("ERROR: Olap test failed for Measuregroup: " + olapCube.MeasureGroups[measuregroup].Name + ".\n\t\t\t" +
                                    "Olap query: " + OlapQueries[testCase] + "\tResult: " + tempOlapResult + "\n\t\t\tSQL query: " + SQLQueries[testCase] +
                                    "\tResult: " + tempSQLResult);

                                retVal = false;
                            }
                            else
                            {
                                //// Success!
                                WarnErrors.Add("Olap test successful for Measuregroup: " + olapCube.MeasureGroups[measuregroup].Name + ".\n\t\t\t" +
                                    "Olap query: " + OlapQueries[testCase] + "\tResult: " + tempOlapResult + "\n\t\t\tSQL query: " + SQLQueries[testCase] +
                                    "\tResult: " + tempSQLResult);

                            }//if CompareResults == true
                        }//if ExecuteQueries
                    }//if NO_VALUE_FOUND
                }// for each query

            }// For All measure groups

            // Close connections
            if (olapServer != null)
            {
                olapServer.Disconnect(true);
            }
            olapServer = null;
            olapDB = null;
            olapCube = null;

            return retVal;
        }// VerifyMeasureVSDimension()



        /// <summary>
        /// This function will construct the Olap queries based on an input test date and Measure/Dimension collections.
        /// </summary>
        /// <param name="InputMeasureGroup">Measure group collection</param>
        /// <param name="QueryBindDate">Input Test date</param>
        /// <returns>A list of Olap MDX queries, one for each applicable Measure/Dimension combination.</returns>
        protected virtual void ConstructQueries(Microsoft.AnalysisServices.MeasureGroup InputMeasureGroup, string TargetMeasure, string TargetDimension, string TestOLAPValue,
            string TestSQLValue, DateRange QueryBindDate, out List<string> SQLQueries, out List<string> OlapQueries)
        {
            OlapQueries = SQLQueries = null;
            string tempOLAPQuery, baseOLAPQuery, tempSQLQuery, baseSQLQuery, dimensionColumnKey, measureColumnKey;
            string workString = "";
            measureColumnKey = "NO_VALUE_FOUND";

            // Extract measures/dimensions from MeasureGroup
            Microsoft.AnalysisServices.MeasureGroupDimensionCollection relatedDimensions;// Associated dimensions of input measure group
            Microsoft.AnalysisServices.MeasureCollection currentMeasures;

            currentMeasures = InputMeasureGroup.Measures;
            relatedDimensions = InputMeasureGroup.Dimensions;

            // Construct base query
            baseOLAPQuery = string.Format("select [Measures].[XX] on columns from (select [YY].&[DD] on columns from [{0}])", InputMeasureGroup.ParentDatabase.Cubes[0].Name);
            baseSQLQuery = string.Format("select tab1.XX from YY as tab1 inner join ZZ as tab2 on tab1.AA = tab2.BB where tab2.CC = DD AND tab1.OfferId <> -1");

            // Base query parts
            string OlapQ_CubeName,  //
                OlapQ_Measure,      // XX
                OlapQ_Dim,          // YY
                OlapQ_DimValue,     // DD
                SqlQ_RetVal,        // XX
                SqlQ_Tab1,          // YY
                SqlQ_Tab2,          // ZZ
                SqlQ_Tab1Join,      // AA
                SqlQ_Tab2Join,      // BB 
                SqlQ_Tab2TestCol,   // CC
                SqlQ_Tab2DimValue;  // DD

            // Initialize lists
            if (OlapQueries == null)
            {
                OlapQueries = new List<string>(400);
            }
            if (SQLQueries == null)
            {
                SQLQueries = new List<string>(400);
            }

            // Browse through all measures
            for (int measure = 0; measure < currentMeasures.Count; measure++)
            {
 
                // Check for matching measure names
                if (currentMeasures[measure].Name.ToUpper() == TargetMeasure.ToUpper())
                {

                    // For each associated dimension
                    for (int dimensions = 0; dimensions < relatedDimensions.Count; dimensions++)
                    {
 
                        //**************
                        // Loop through all dimension Hierarchies if present
                        //**************
                        for (int i = 0; i < relatedDimensions[dimensions].CubeDimension.Dimension.Hierarchies.Count; i++)
                        {

                            // Loop through all Levels in a Hierarchy
                            for (int j = 0; j < relatedDimensions[dimensions].CubeDimension.Dimension.Hierarchies[i].Levels.Count; j++)
                            {

                                // Check for matching dimension names
                                if (relatedDimensions[dimensions].CubeDimension.Dimension.Hierarchies[i].Levels[j].Name.ToUpper() == TargetDimension)
                                {

                                    // **********************
                                    // Initialize Queries
                                    // **********************
                                    OlapQ_Measure = OlapQ_Dim = OlapQ_DimValue = SqlQ_RetVal = SqlQ_Tab1 = SqlQ_Tab2 = SqlQ_Tab1Join = SqlQ_Tab2Join = SqlQ_Tab2TestCol = SqlQ_Tab2DimValue = "";

                                    tempOLAPQuery = baseOLAPQuery;
                                    tempSQLQuery = baseSQLQuery;

                                    OlapQ_CubeName = InputMeasureGroup.ParentDatabase.Cubes[0].Name;
                                    OlapQ_Measure = currentMeasures[measure].Name;


                                    // Update SQL Query return parameter
                                    workString = currentMeasures[measure].Source.ToString();
                                    if (workString.Contains("."))
                                    {
                                        workString = workString.Substring(workString.IndexOf(".") + 1);
                                    }
                                    SqlQ_RetVal = workString;

                                    // Check the type of Binding to source table
                                    if (currentMeasures[measure].Source.Source is Microsoft.AnalysisServices.RowBinding)
                                    {
                                        // Get Measure Information
                                        workString = ((Microsoft.AnalysisServices.RowBinding)(currentMeasures[measure].Source.Source)).TableID;
                                    }
                                    else // Column binding
                                    {
                                        workString = currentMeasures[measure].Source.ToString();
                                        workString = workString.Substring(0, workString.IndexOf("."));
                                    }
                                    SqlQ_Tab1 = workString;
                                    // **********************
                                    // **********************

                                    // Update SQL Query dimension column
                                    workString = relatedDimensions[dimensions].CubeDimension.Dimension.KeyAttribute.KeyColumns[0].Source.ToString();
                                    dimensionColumnKey = workString.Substring(workString.IndexOf(".") + 1);
                                    SqlQ_Tab2Join = dimensionColumnKey;

                                    // Add Olap dimension
                                    OlapQ_Dim = relatedDimensions[dimensions].CubeDimension.Dimension.Name + "].[" + relatedDimensions[dimensions].CubeDimension.Dimension.Hierarchies[i].Levels[j].Name;
                                    OlapQ_DimValue = TestOLAPValue;

                                    // Find dimension keys - SQL mapping
                                    if (relatedDimensions[dimensions].CubeDimension.Dimension.Hierarchies[i].Levels[j].SourceAttribute != null)
                                    {
                                        //for (int keys = 0; keys < relatedDimensions[dimensions].CubeDimension.Dimension.Hierarchies[i].Levels[j].SourceAttribute.KeyColumns.Count; keys++)
                                        if (relatedDimensions[dimensions].CubeDimension.Dimension.Hierarchies[i].Levels[j].SourceAttribute.KeyColumns.Count > 0)
                                        {
  
                                            // Get column name
                                            workString = relatedDimensions[dimensions].CubeDimension.Dimension.Hierarchies[i].Levels[j].SourceAttribute.KeyColumns[0].Source.ToString();
                                            workString = workString.Substring(workString.IndexOf(".") + 1);
                                            SqlQ_Tab2TestCol = workString;

                                            // Get dimension table name
                                            workString = relatedDimensions[dimensions].CubeDimension.Dimension.Hierarchies[i].Levels[j].SourceAttribute.KeyColumns[0].Source.ToString();
                                            workString = workString.Substring(0, workString.IndexOf("."));
                                            SqlQ_Tab2 = workString;

                                            SqlQ_Tab2DimValue = TestSQLValue;

                                            // Get Measure source column
                                            // We have to loop through here since we don't know which attribute contains the column definition.
                                            // ** NOTE: THIS LOGIC DOESN'T CATCH REFERENCED DIMENSIONS SINCE ALL THE SOURCE DATA IS INHERITED **
                                            for (int inh = 0; inh < ((Microsoft.AnalysisServices.RegularMeasureGroupDimension)relatedDimensions[dimensions]).Attributes.Count; inh++)
                                            {
                                                if ((((Microsoft.AnalysisServices.DataItem)(((Microsoft.AnalysisServices.RegularMeasureGroupDimension)relatedDimensions[dimensions]).Attributes[inh].KeyColumns[0].Source.Parent)).Source) is Microsoft.AnalysisServices.ColumnBinding)
                                                {
                                                    workString = ((Microsoft.AnalysisServices.ColumnBinding)(((Microsoft.AnalysisServices.DataItem)(((Microsoft.AnalysisServices.RegularMeasureGroupDimension)relatedDimensions[dimensions]).Attributes[inh].KeyColumns[0].Source.Parent)).Source)).ColumnID;
                                                    measureColumnKey = workString;
                                                    break;
                                                }
                                            }
                                            SqlQ_Tab1Join = measureColumnKey;

                                            // Since the OLAP query is from aggregated data, we need to verify if the query we are doing consists of
                                            // row counts, or if we have to add a SUM() aggregation, or if it is a 'distinct count'
                                            if (currentMeasures[measure].AggregateFunction == Microsoft.AnalysisServices.AggregationFunction.DistinctCount)
                                            {
                                                SqlQ_RetVal = "COUNT(DISTINCT tab1." + SqlQ_RetVal + ")";
                                            }
                                            else if (currentMeasures[measure].AggregateFunction == Microsoft.AnalysisServices.AggregationFunction.Sum)
                                            {
                                                SqlQ_RetVal = "SUM( tab1." + SqlQ_RetVal + ")";
                                            }
                                            else
                                            {
                                                SqlQ_RetVal = "COUNT(*)";
                                            }

                                            FormatQueryText(OlapQ_CubeName, OlapQ_Measure, OlapQ_Dim, OlapQ_DimValue, SqlQ_RetVal, SqlQ_Tab1, SqlQ_Tab2, SqlQ_Tab1Join, SqlQ_Tab2Join, SqlQ_Tab2TestCol, SqlQ_Tab2DimValue, out tempSQLQuery, out tempOLAPQuery);
                                            // Add query to group
                                            SQLQueries.Add(tempSQLQuery);
                                            OlapQueries.Add(tempOLAPQuery);

                                        }// For sourceAttribute.KeyColumns

                                    }// If sourceAttribute != null

                                }//For each Hierarchy Level

                            }//if(Levels[j].Name.ToUpper() == TargetDimension)

                        }//For each dimension Hierarchy ***

                        // Reset column keys
                        measureColumnKey = "NO_VALUE_FOUND";


                        //**************
                        // Loop through dimension attributes
                        //**************
                        for (int attr = 0; attr < relatedDimensions[dimensions].CubeDimension.Dimension.Attributes.Count; attr++)
                        {
                            // Skip any 'HIDDEN' attributes
                            if (relatedDimensions[dimensions].CubeDimension.Dimension.Attributes[attr].AttributeHierarchyVisible == false)
                            {
                                continue;
                            }

                            // Check for matching dimensions
                            if (relatedDimensions[dimensions].CubeDimension.Dimension.Attributes[attr].Name.ToUpper() == TargetDimension.ToUpper())
                            {

                                // **********************
                                // Initialize Queries
                                // **********************
                                OlapQ_Measure = OlapQ_Dim = OlapQ_DimValue = SqlQ_RetVal = SqlQ_Tab1 = SqlQ_Tab2 = SqlQ_Tab1Join = SqlQ_Tab2Join = SqlQ_Tab2TestCol = SqlQ_Tab2DimValue = "";

                                tempOLAPQuery = baseOLAPQuery;
                                tempSQLQuery = baseSQLQuery;

                                OlapQ_CubeName = InputMeasureGroup.ParentDatabase.Cubes[0].Name;
                                OlapQ_Measure = currentMeasures[measure].Name;

                                // Update SQL Query return parameter
                                workString = currentMeasures[measure].Source.ToString();
                                if (workString.Contains("."))
                                {
                                    workString = workString.Substring(workString.IndexOf(".") + 1);
                                }
                                SqlQ_RetVal = workString;

                                // Check the type of Binding to source table to set the source fact table
                                if (currentMeasures[measure].Source.Source is Microsoft.AnalysisServices.RowBinding)
                                {
                                    workString = currentMeasures[measure].Source.ToString();
                                    workString = ((Microsoft.AnalysisServices.RowBinding)(currentMeasures[measure].Source.Source)).TableID;

                                }
                                else
                                {
                                    workString = currentMeasures[measure].Source.ToString();
                                    workString = workString.Substring(0, workString.IndexOf("."));
                                }
                                SqlQ_Tab1 = workString;
                                // **********************
                                // **********************

                                // Add Olap dimension
                                OlapQ_Dim = relatedDimensions[dimensions].CubeDimension.Dimension.Name + "].[" + relatedDimensions[dimensions].CubeDimension.Dimension.Attributes[attr].Name;

                                // Set Dimension values:
                                OlapQ_DimValue = TestOLAPValue;

                                // Find dimension keys - SQL mapping
                                //for (int keys = 0; keys < relatedDimensions[dimensions].CubeDimension.Dimension.Attributes[attr].KeyColumns.Count; keys++)
                                if (relatedDimensions[dimensions].CubeDimension.Dimension.Attributes[attr].KeyColumns.Count > 0)
                                {
 
                                    // Get Column name
                                    workString = relatedDimensions[dimensions].CubeDimension.Dimension.Attributes[attr].NameColumn.ToString();
                                    workString = workString.Substring(workString.IndexOf(".") + 1);
                                    SqlQ_Tab2TestCol = workString;

                                    // Get Dimension Table name
                                    workString = relatedDimensions[dimensions].CubeDimension.Dimension.Attributes[attr].KeyColumns[0].Source.ToString();
                                    workString = workString.Substring(0, workString.IndexOf("."));
                                    SqlQ_Tab2 = workString;

                                    // Get Measure Source column
                                    workString = relatedDimensions[dimensions].CubeDimension.Dimension.KeyAttribute.KeyColumns[0].Source.ToString();
                                    dimensionColumnKey = workString.Substring(workString.IndexOf(".") + 1);
                                    SqlQ_Tab2Join = dimensionColumnKey;

                                    // Set Dimension values:
                                    //      Get dimension values from test
                                    SqlQ_Tab2DimValue = TestSQLValue;

                                    // Get Measure source column
                                    // We have to loop through here since we don't know which attribute contains the column definition.
                                    // ** NOTE: THIS LOGIC DOESN'T CATCH REFERENCED DIMENSIONS SINCE ALL THE SOURCE DATA IS INHERITED **
                                    for (int inh = 0; inh < ((Microsoft.AnalysisServices.RegularMeasureGroupDimension)relatedDimensions[dimensions]).Attributes.Count; inh++)
                                    {
                                        if ((((Microsoft.AnalysisServices.DataItem)(((Microsoft.AnalysisServices.RegularMeasureGroupDimension)relatedDimensions[dimensions]).Attributes[inh].KeyColumns[0].Source.Parent)).Source) is Microsoft.AnalysisServices.ColumnBinding)
                                        {
                                            workString = ((Microsoft.AnalysisServices.ColumnBinding)(((Microsoft.AnalysisServices.DataItem)(((Microsoft.AnalysisServices.RegularMeasureGroupDimension)relatedDimensions[dimensions]).Attributes[inh].KeyColumns[0].Source.Parent)).Source)).ColumnID;
                                            measureColumnKey = workString;
                                            break;
                                        }
                                    }
                                    SqlQ_Tab1Join = measureColumnKey;

                                    // Since the OLAP query is from aggregated data, we need to verify if the query we are doing consists of
                                    // row counts, or if we have to add a SUM() aggregation, or if it is a 'distinct count'
                                    if (currentMeasures[measure].AggregateFunction == Microsoft.AnalysisServices.AggregationFunction.DistinctCount)
                                    {
                                        SqlQ_RetVal = "COUNT(DISTINCT tab1." + SqlQ_RetVal + ")";
                                    }
                                    else if (currentMeasures[measure].AggregateFunction == Microsoft.AnalysisServices.AggregationFunction.Sum)
                                    {
                                        SqlQ_RetVal = "SUM( tab1." + SqlQ_RetVal + ")";
                                    }
                                    else
                                    {
                                        // BUG BUG
                                        SqlQ_RetVal = "COUNT(*)";
                                    }

                                    FormatQueryText(OlapQ_CubeName, OlapQ_Measure, OlapQ_Dim, OlapQ_DimValue, SqlQ_RetVal, SqlQ_Tab1, SqlQ_Tab2, SqlQ_Tab1Join, SqlQ_Tab2Join, SqlQ_Tab2TestCol, SqlQ_Tab2DimValue, out tempSQLQuery, out tempOLAPQuery);

                                    // Add queries to group
                                    SQLQueries.Add(tempSQLQuery);
                                    OlapQueries.Add(tempOLAPQuery);

                                }// For each attribute key

                            }// If(Dimension Attribute == TestDimension)

                        }//For each dimension attribute

                    }// for all dimensions


                }// If(currentMeasures[measure] == TargetMeasure) // Check for matching measure

            }// for all measures

            // Reset list sizes
            SQLQueries.TrimExcess();
            OlapQueries.TrimExcess();

        }// ConstructQueries()


        /// <summary>
        /// This function will format the SQL and Olap queries based on the individual components passed as parameters. The resulting queries will be returned as 'out'
        /// parameters SqlQuery and Olapquery. If there is an error while constructing the query, the return value will be 'NO_VALUE_FOUND'.
        /// </summary>
        /// <param name="OlapQ_CubeName">Target Olap Cube Name</param>
        /// <param name="OlapQ_Measure">Source Measure for Olap query</param>
        /// <param name="OlapQ_Dim">Dimension for Olap query</param>
        /// <param name="OlapQ_DimValue">Specific Dimension value for Olap Query</param>
        /// <param name="SqlQ_RetVal">SQL query return, normally it is a COUNT(x) or SUM(x)</param>
        /// <param name="SqlQ_Tab1">First table - usually the 'FACT' table to use in query</param>
        /// <param name="SqlQ_Tab2">Second table - usually the 'Dimension' table to use in query</param>
        /// <param name="SqlQ_Tab1Join">Fact table field to use in 'JOIN'</param>
        /// <param name="SqlQ_Tab2Join">Dimension table field to use in 'JOIN'</param>
        /// <param name="SqlQ_Tab2TestCol">Dimension field to compare against test value</param>
        /// <param name="SqlQ_Tab2DimValue">Test value for Dimension table</param>
        /// <param name="SqlQuery">OUT - Output Sql query</param>
        /// <param name="OlapQuery">OUT - Output Olap query</param>
        protected virtual void FormatQueryText(string OlapQ_CubeName, string OlapQ_Measure, string OlapQ_Dim, string OlapQ_DimValue,
            string SqlQ_RetVal, string SqlQ_Tab1, string SqlQ_Tab2, string SqlQ_Tab1Join, string SqlQ_Tab2Join, string SqlQ_Tab2TestCol, string SqlQ_Tab2DimValue, out string SqlQuery, out string OlapQuery)
        {
            OlapQuery = SqlQuery = "NO_VALUE_FOUND";

            // Base queries
            StringBuilder baseOLAPQuery = new StringBuilder(string.Format("select [Measures].[{0}] on columns from (select [{1}].&[{2}] on columns from [{3}])",
                OlapQ_Measure,
                OlapQ_Dim,
                OlapQ_DimValue,
                OlapQ_CubeName));
            StringBuilder baseSQLQuery = new StringBuilder(string.Format("select {0} from {1} as tab1 inner join {2} as tab2 on tab1.{3} = tab2.{4} where tab2.{5} = {6} AND tab1.OfferId <> -1",
                SqlQ_RetVal,
                SqlQ_Tab1,
                SqlQ_Tab2,
                SqlQ_Tab1Join,
                SqlQ_Tab2Join,
                SqlQ_Tab2TestCol,
                SqlQ_Tab2DimValue));

            // Custom Formatting..

            // Replace %0 with *
            baseSQLQuery = baseSQLQuery.Replace("%0", "*");
            // Replace dbo_
            baseSQLQuery = baseSQLQuery.Replace("dbo_", "dbo.");

            OlapQuery = baseOLAPQuery.ToString();
            SqlQuery = baseSQLQuery.ToString();
        }//FormatQueryText


        /// <summary>
        /// Execute the input SQL and Olap queries and return the result as 'out' parameters respectively
        /// </summary>
        /// <param name="OlapQuery">Olap MDX query</param>
        /// <param name="SQLQuery">Related SQL query to the 'OlapQuery' parameter</param>
        /// <param name="OlapResult">Result of Olap query - only the first result returned, so queries are assummed to return a single value.</param>
        /// <param name="SQLResult">Result of SQL query - only the first result returned, so queries are assummed to return a single value.</param>
        /// <returns>True if successful execution, false if error, or if queries were missing parameters</returns> 
        protected virtual bool ExecuteQueries(string OlapQuery, string SQLQuery, out string OlapResult, out string SQLResult)
        {
            OlapResult = ""; SQLResult = "";
            bool retVal = true;

            // Get Database pointers
            ReportingCommon reportingCommon = ReportingCommon.Instance;
            ReportingDB reportingdb = (ReportingDB)reportingCommon.ReportingDB;

            // Ref object to execute queries against
            ServerTestFramework.STFLive.Reporting.TestRefObject trefo = new TestRefObject();

            // Execute Olap Query
            trefo.DebugQuery = OlapQuery;
            ReportingData olapData;
            try
            {
                // Execute Olap query
                OlapResult = RunDebugQuery(trefo, out olapData);

                // Check if result is in data object
                if (OlapResult == "")
                {
                    if (olapData.RawData != null)
                    {
                        OlapResult = olapData.RawData.ToString();
                    }
                }
            }
            catch (Exception exce)
            {
                // Display error and clear result
                OlapResult = "Error executing OLAP query: " + exce.Message + "\n" + exce.StackTrace;
                retVal = false;
            }

            // Execute SQL Query
            trefo.DebugQuery = SQLQuery;
            try
            {
                SQLResult = reportingdb.RunDebugQuery(trefo);
            }
            catch (Exception exce)
            {
                // Display error and clear result
                SQLResult = "Error executing SQL query: " + exce.Message + "\n" + exce.StackTrace;
                retVal = false;
            }
            return retVal;
        }//ExecuteQueries()


        /// <summary>
        /// Compare the results of the SQL and Olap queries
        /// </summary>
        /// <param name="OlapResult">Olap query results</param>
        /// <param name="SQLResult">SQL query results</param>
        /// <returns>True if values are similar, false otherwise</returns>
        protected virtual bool CompareResults(string OlapResult, string SQLResult)
        {
            bool testPass = false;
            double num1, num2;

            // Check for valid parameters
            if (OlapResult == string.Empty || OlapResult == "" ||
                SQLResult == string.Empty || SQLResult == "")
            {
                // Return False: no data to compare
            }

            // Try numeric comparison
            try
            {
                // Try to parse into a double
                num1 = Convert.ToDouble(OlapResult);
                num2 = Convert.ToDouble(SQLResult);

                // Round to same number of decimal places
                num1 = Math.Round(num1, 4);
                num2 = Math.Round(num2, 4);

                // Compare values
                if ((num1 == num2) && (num1 != 0) && (num2 != 0))
                {
                    testPass = true;
                }
            }
            catch (FormatException) // Format Exceptions are thrown by Convert.ToDouble() when trying to parse a string as a number
            {
                // Do string comparison
                if (OlapResult.ToUpper() == SQLResult.ToUpper())
                {
                    testPass = true;
                }
            }//catch


            return testPass;
        }//CompareResults()

    }
}