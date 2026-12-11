using System;
using System.Collections.Specialized;
using ServerTestFramework.STFLive.Reporting;



namespace ServerTestFramework.STFLive.Reporting
{


    /// <summary>
    /// Generic Olap Data class
    /// </summary>
    public class OlapGenericData : ReportingData
    {
        protected ReportingDatabase _source;
        protected ReportingDataType _objectType;
        protected InternalDataType _dataType;

        protected object _rawData;

        protected NameValueCollection _dataCollection;

        /// <summary>
        /// Constructor
        /// </summary>
        public OlapGenericData()
        {
            _objectType = ReportingDataType.OlapGenericData;
            _rawData = null;
        }

        /// <summary>
        /// Data source: UODB, SSIS, ReportingDB, etc
        /// </summary>
        public override ReportingDatabase Source
        {
            get { return _source; }
            set { _source = value; }
        }

        /// <summary>
        ///  Get ReportingData object type
        /// </summary>
        public override ReportingDataType ObjectType
        {
            get { return _objectType; }
        }

        /// <summary>
        /// Get internal data type (Queries, Raw, Counts)
        /// </summary>
        public override InternalDataType DataType
        {
            get { return _dataType; }
            set { _dataType = value; }
        }


        /// <summary>
        /// ReportingData is a series of tables and respective row counts
        /// </summary>
        public override NameValueCollection TableCounts
        {
            set { _dataCollection = TableCounts; }
            get { return _dataCollection; }
        }

        /// <summary>
        /// Raw object data (Caller must know how to cast the data)
        /// </summary>
        public override object RawData
        {
            set { _rawData = value; }
            get { return _rawData; }
        }


    }//Generic Olap data class










}//Namespace