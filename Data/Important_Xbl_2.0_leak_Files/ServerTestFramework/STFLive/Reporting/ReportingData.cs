using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;



namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// A reference object class representing a data set
    /// </summary>
    public abstract class ReportingData : ReportingReferenceObject
    {
        /// <summary>
        /// Data source: UODB, SSIS, ReportingDB, etc
        /// </summary>
        public abstract ReportingDatabase Source
        {
            get;
            set;
        }

        /// <summary>
        ///  Get ReportingData object type
        /// </summary>
        public abstract ReportingDataType ObjectType
        {
            get;            
        }

        /// <summary>
        /// Get internal data type (Queries, Raw, Counts)
        /// </summary>
        public abstract InternalDataType DataType
        {
            get;
            set;
        }


        /// <summary>
        /// List of queries
        /// </summary>
        public virtual Hashtable Queries
        {
            set { }
            get { return null; }
        }

        /// <summary>
        /// Raw object data (Caller must know how to cast the data)
        /// </summary>
        public virtual object RawData
        {
            set { }
            get { return null; }   
        }

        /// <summary>
        /// ReportingData is a series of tables and respective row counts
        /// </summary>
        public virtual NameValueCollection TableCounts
        {
            set { }
            get { return null; }
        }


        /// <summary>
        /// This classifies the data that a ReportingData object contains
        /// </summary>
        public enum InternalDataType
        {
            /// <summary>
            ///  ReportingData object is a query or set of queries
            /// </summary>
            Query,

            /// <summary>
            /// ReportingData object contains raw data
            /// </summary>
            RawData,

            /// <summary>
            /// ReportingData object contains a set of tables and respective rowcounts
            /// </summary>
            TableCounts
        }
    }
}