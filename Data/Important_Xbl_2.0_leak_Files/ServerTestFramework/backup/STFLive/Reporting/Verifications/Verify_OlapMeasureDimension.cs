using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Text;
using System.Data;
using System.Xml;

// STF
using ServerTestFramework.STFLive.Database;
//using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting
{
    public class Verify_OlapMeasureDimension : ReportingVerification
    {
        public string OlapDatabase
        {
            get { return m_InitialDB; }
            set { m_InitialDB = value; }
        }

        private string m_Cube;   // Olap Cube Name
        public string Cube
        {
            get { return m_Cube; }
            set { m_Cube = value; }
        }

        private string m_Measure;   // Olap Cube Measure Name
        public string Measure
        {
            get { return m_Measure; }
            set { m_Measure = value; }
        }

        private string m_Dimension; // Olap Cube Dimension Name
        public string Dimension
        {
            get { return m_Dimension; }
            set { m_Dimension = value; }
        }

        private string m_TestOLAPValue; // Olap Cube Dimension value to use in verifications
        public string TestOLAPValue
        {
            get { return m_TestOLAPValue; }
            set { m_TestOLAPValue = value; }
        }

        private string m_TestSQLValue; // SQL table value to use in verifications - this corresponds to TestOLAPValue
        public string TestSQLValue
        {
            get { return m_TestSQLValue; }
            set { m_TestSQLValue = value; }
        }

        private DateRange m_TestDate; // Test Date to use
        public DateRange TestDate
        {
            get { return m_TestDate; }
            set { m_TestDate = value; }
        }


        // Constructor
        public Verify_OlapMeasureDimension()
        {
            m_InitialServer = "";//ReportingMachines.OLAP
            m_InitialDB = "GameUsage";
            m_Completed = false;
            m_HResult = 0;
        }
        


    }// Verify_OlapMeasureDimension

}//Reporting Namespace
