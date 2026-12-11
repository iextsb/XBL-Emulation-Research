using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Text;
using System.Data;
using System.Xml;

// STF
using ServerTestFramework.STFLive.Database;
using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// ReportingData object to submit queries to OlapDB for reports
    /// </summary>
    public class OlapReportData : ReportingData
    {        
        /// <summary>
        /// Data source: UODB, SSIS, ReportingDB, etc
        /// </summary>        
        private OLAPDB m_Source;
        public override ReportingDatabase Source
        {
            set { m_Source = (OLAPDB)value; }
            get { return m_Source; }
        }

        /// <summary>
        ///  Get ReportingData object type
        /// </summary>        
        public override ReportingDataType ObjectType
        {
            get { return ReportingDataType.OlapReportData; }
        }

        /// <summary>
        /// Get internal data type (Queries, Raw, Counts)
        /// </summary>
        private InternalDataType m_DataType;
        public override InternalDataType DataType
        {
            get { return m_DataType; }
            set { m_DataType = value; }
        }


        /// <summary>
        /// List of queries
        /// </summary>
        private Hashtable m_Queries;
        public override Hashtable Queries
        {
            set { m_Queries = value; }
            get { return m_Queries; }
        }

        /// <summary>
        /// Raw object data (Caller must know how to cast the data)
        /// </summary>
        private Hashtable m_RawData;
        public override object RawData
        {
            set { m_RawData = (Hashtable)value; }
            get { return m_RawData; }
        }

        /// <summary>
        /// Report that this data object maps to
        /// </summary>
        private XBLReports m_ReportType;
        public XBLReports ReportType
        {
            get { return m_ReportType; }    
        }

       
        /// <summary>
        /// Run a query in OLAPDB to obtain the raw data
        /// </summary>
        /// <returns></returns>
        public override string RunDebugQuery()
        {
            return base.RunDebugQuery();
        }


   
        /// <summary>
        /// Initialize ReportingData object.
        /// ** In the future this should be modified to generate dynamic data **
        /// </summary>
        public void InitializeDataObject(XBLReports ReportType)
        {                        
            // Flag internal data as a set of queries
            m_DataType =  ReportingData.InternalDataType.Query;
            
            // Set report type
            m_ReportType = ReportType;

            // Initialize the Data Object based on Reports
            switch (ReportType)
            {
                case XBLReports.MarketplaceDownloadSummary:
                    // Call function to load queries
                    m_Queries = GetReportDataQueries("Test_Script_MarketplaceDownloadSummary.xml");                        

                    break;
                case XBLReports.MarketplaceScorecard:
                    // Call function to load querie:
                    m_Queries = GetReportDataQueries("Test_Script_MarketplaceDownloadSummary.xml");                        
                    break;
                // ADD MORE CASES
                default:
                    throw new Exception("Error: OlapReportData object Report type not specified");                 
            }
            
        }// InitializeDataObject()


        /// <summary>
        /// Parse the Report Test Script and extract all OLAP queries with their respective
        /// report section and test case.
        /// </summary>
        /// <param name="TestScriptFileName">Report Test script file</param>
        /// <returns>Hashtable in the form of (Key)ReportQueryNumber (Value)|ReportSectionNumber|TestCaseNumber|Query|</returns>
        private Hashtable GetReportDataQueries(string TestScriptFileName)
        {
            XmlReader reader; XmlDocument doc;
            XmlNodeList genericList, testCaseList, testStepList;
            Hashtable result = null;
            string[] queryInfo;
            int queryNumber = 0;
            
            // Open the XML File and parse it
            reader = XmlReader.Create(TestScriptFileName);
            doc = new XmlDocument();
            doc.Load(reader);

            // Get Report Sections
            genericList = doc.GetElementsByTagName("ReportSection");
            if (genericList.Count <= 0)
            {
                throw new Exception("Error: No valid sections found in report test script");
            }
            
            // Initialize Hashtable based on number of report sections
            result = new Hashtable(genericList.Count);

            // Populate result with queries
            // Go through each section
            foreach (XmlNode section in genericList)
            {                
                testCaseList = section.ChildNodes;
                // Go through each test case
                foreach (XmlNode testCase in testCaseList)
                {
                    testStepList = testCase.ChildNodes;
                    queryInfo = new string[3];
                    // Go through each test step
                    foreach (XmlNode testStep in testStepList)
                    {                        
                        // Skip other test steps
                        if (testStep.Name != "OlapQuery")
                        {
                            continue;
                        }
                        // Get Section
                        queryInfo[0] = section.Attributes.GetNamedItem("id").Value;
                        // Get Test Case #
                        queryInfo[1] = testCase.Attributes.GetNamedItem("id").Value;
                        // Get Query
                        queryInfo[2] = testStep.InnerText;                        
                        result.Add(queryNumber, queryInfo);
                        queryNumber++;
                        break;
                    }
                }
            }
            // Close objects
            reader.Close();
            reader = null;
            doc = null;

            return result;
        }// GetReportDataQueries()


     
    }//class OlapReportData

}
