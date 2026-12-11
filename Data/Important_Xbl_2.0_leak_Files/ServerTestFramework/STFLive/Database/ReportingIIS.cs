using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;

using ServerTestFramework.STFLive.Reporting;
using ServerTestFramework.STFLive.Reporting.Service;

namespace ServerTestFramework.STFLive.Database
{
    /// <summary>
    /// Reporting Common Code object to extend the ReportingService Proxy class
    /// </summary>
    public class ReportingIIS : ServerTestFramework.STFLive.Reporting.ReportingDatabase 
    {
        private ServerTestFramework.STFLive.Reporting.Service.ReportingService _reportingService;   // Reporting Service

        private string m_DatabaseName = "ReportingIIS";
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

        // Get Server Name (URL)
        private string m_ComponentName = "Uninitialized";
        public override string ComponentName
        {
            get {return m_ComponentName;}            
        }
        

        public ReportingIIS()
        {
            _reportingService = new ReportingService(null);
        }

        public ReportingIIS(string ReportingURL)
        {
            if (ReportingURL == null)
            {
                // By default use STRESSNET Report Server URL
                ReportingURL = "https://reports.test.xboxlive.com/ReportServer/ReportService.asmx";
                
            }
            // Initialize Proxy class
            _reportingService = new ReportingService(ReportingURL);
            m_ComponentName = ReportingURL;            
        }

        /// <summary>
        /// Submit a report request to the Reporting Web Service. 
        /// </summary>
        /// <param name="ReportPath">Full path of the report in the web server. Example: XBOX Live New Portal\Title Usage Report\Title Usage Summary</param>
        /// <param name="SavePath">Path of report export file</param>
        /// <param name="FileName">Name of report export file</param>
        /// <param name="ReportParameters">Name/Value Collection of report input parameters to submit to the server. 
        /// These input parameters can be found in the report RDL</param>
        /// <param name="ReportFormat">Report export format. Default format is XML</param>
        /// <returns>True if execution was successful</returns>
        public bool GetXMLReportingServerData(string ReportPath, string SavePath, string FileName, NameValueCollection ReportParameters, string ReportFormat)
        {
            string Savepathfilename = SavePath + FileName;            
            
            // Render arguments
            byte[] result = null;
            //string reportPath = "/XBOX Live New Portal/Administrative Reports/Daily Component Process";
            string reportPath = ReportPath;
            int totalParams = 0;
            string format;

            // Check for valid parameters. ReportParameters is not checked because a report may not require inputs
            if (ReportPath == null || SavePath == null || FileName == null)
            {
                return false;
            }
            if (ReportFormat == null)
            {
                // load the binary into an XML document //OTHER FORMATS format = "CSV" or format = "MHTML";
                format = "XML";
            }
            else
            {
                format = ReportFormat;
            }
            if (ReportParameters != null)
            {
                totalParams = ReportParameters.Count;
            }                                   

            // Comment the line above and uncomment the lines below if using a Report Service proxy class from WSDL                
            _reportingService.Credentials = System.Net.CredentialCache.DefaultCredentials;

            System.Xml.XmlDocument doc = new System.Xml.XmlDocument();

            // ***
            // REPORT PARAMETERS
            // ***
            ParameterValue[] parameters = new ParameterValue[totalParams];

            for (int i = 0; i < totalParams; i++)
            {
                parameters[i] = new ParameterValue();
                parameters[i].Name = ReportParameters.AllKeys[i];
                parameters[i].Value = ReportParameters.Get(i);

                // Search for Multi-value parameters and set the parameter names to be the same
                for (int j = 0; j < totalParams; j++)
                {
                    if (ReportParameters.AllKeys[i].Substring(0, ReportParameters.AllKeys[i].Length - 3) ==
                        ReportParameters.GetKey(j))
                    {
                        parameters[i].Name = ReportParameters.GetKey(j);
                        break;
                    }
                }
            }

            // Report request parameters
            DataSourceCredentials[] credentials = null;
            string historyID = null;
            string showHideToggle = null;

            // OUT parameters
            string mimeType;
            string encoding;
            Warning[] warnings = null;
            string[] streamIDs = null;
            ParameterValue[] reportHistoryParameters = null;

            // XML Format options
            string devInfo = @"<DeviceInfo><Indented>True</Indented><FileExtension>xml</FileExtension></DeviceInfo>";

            SessionHeader sh = new SessionHeader();
            _reportingService.SessionHeaderValue = sh;

            // Set Timeout limit
            _reportingService.Timeout = 450000;// 300000; // 5 MINUTES WAIT LIMIT                        

            // Submit repor request
            result = _reportingService.Render(reportPath, format, historyID, devInfo, parameters, credentials,
                showHideToggle, out encoding, out mimeType, out reportHistoryParameters, out warnings, out streamIDs);

            // Save report as an xml file
            doc.Load(new System.IO.MemoryStream(result));
            doc.Save(Savepathfilename);
                        
            return true;
        } // GetXMLReportData()


        /// <summary>
        /// Get report parameters from Service.
        /// </summary>
        /// <param name="ReportPath">Path to report</param>
        /// <returns>String of parameter names</returns>
        public List<string> GetReportParameters(string ReportPath)
        {
            DataSourceCredentials[] credentials = null;
            string historyID = null; List<string> retVal = null;
            ParameterValue[] reportHistoryParameters = null;
            ReportParameter[] rparms = null;

            // Check parameters
            if (ReportPath == null || ReportPath == "")
            {
                throw new Exception("Reporting Service Error: Invalid ReportPath - GetReportParameters()");
            }

            // Set credentials for connection
            _reportingService.Credentials = System.Net.CredentialCache.DefaultCredentials;

            SessionHeader sh = new SessionHeader();
            _reportingService.SessionHeaderValue = sh;

            // Set Timeout limit
            _reportingService.Timeout = 450000;

            // Get report parameters
            rparms = _reportingService.GetReportParameters(ReportPath, historyID, false, reportHistoryParameters, credentials);

            // Get Parameter Names
            retVal = new List<string>(rparms.Length);
            foreach (ReportParameter rparm in rparms)
            {
                retVal.Add(rparm.Name);
            }

            return retVal;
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
        /// Runs a query against the tables for this database using the data available in the reference objects
        /// </summary>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public override string RunDebugQuery(ReportingReferenceObject reportingRefObject) 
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
            throw new Exception("This functionality is not currently available");
        }
        /// <summary>
        /// Queues a job to be run using the specified parameters for that job (specific to that job)
        /// Validates that this job can be run on this server
        /// </summary>
        /// <param name="jobType">Type of job to be run</param>
        /// <returns>Could job be queued</returns>
        public override ReportingJob QueueJob(ReportingJobType jobType, ReportingJobParameters jobParameters)
        {
            throw new Exception("This functionality is not currently available");
        }
        /// <summary>
        /// Runs the queued jobs
        /// </summary>
        /// <returns>An array list with the return values with the associated ReportingJob Objects which contain the results of each job</returns>
        public override List<ReportingJob> RunJobs()
        {
            throw new Exception("This functionality is not currently available");
        }
    
        /// <summary>
        /// Updates the status of the queued jobs. *Note that only jobs that have already been started will be updated*
        /// </summary>
        /// <returns>An array list of the currently queued jobs with their updated status</returns>>        
        public override List<ReportingJob> GetCurrentJobStatus()
        {
            throw new Exception("This functionality is not currently available");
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
