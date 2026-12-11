using System;
using System.Collections;
using System.Collections.Generic;
using ServerTestFramework.STFLive.Reporting;


public class RealtimeDBStressData : ReportingData
{
    
    /// <summary>
    /// Data source: UODB, SSIS, ReportingDB, etc
    /// </summary>
    private ReportingDatabase m_Source;
    public override ReportingDatabase Source
    {
        get { return m_Source; }
        set { m_Source = value; }
    }

    /// <summary>
    ///  Get ReportingData object type
    /// </summary>
    private ReportingDataType m_ObjectType;
    public override ReportingDataType ObjectType
    {
        get { return m_ObjectType; }
    }

    /// <summary>
    /// Get internal data type (Queries, Raw, Counts)
    /// </summary>
    private InternalDataType m_DataType;
    public override InternalDataType DataType
    {
        set { throw new Exception("ERROR: RealtimeDBStressData class only supports Query InternalDataType"); }
        get { return m_DataType; }        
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
    /// Constructor
    /// </summary>
    public RealtimeDBStressData()
    {
        // Store all of the Queries in the HashTable
        m_Queries = null;
        m_ObjectType = ReportingDataType.RealtimeDBStressData;
        m_DataType = InternalDataType.Query;
    }
    



}//RealtimeDBStressData class