using System;

namespace ServerTestFramework.STFLive.Reporting
{
    public enum ReportingEventType
    {
        PresenceTitleStart,
        PresenceTitleEnd,
        PresenceSessionStart,
        PresenceSessionEnd,
        PresenceGuestChange,
        XboxContentReferral,
        Xbox360ContentReferral
     
    }

    public enum ReportingDataType
    {
        OlapReportData,
        OlapGenericData,
        RealtimeDBStressData
    }

    public class ReportingReferenceObjectFactory
    {
        private ReportingReferenceObjectFactory()
        {

        }

        private static ReportingReferenceObjectFactory m_Instance = null;

        public static ReportingReferenceObjectFactory Instance
        {
            get
            {
                if (m_Instance == null)
                    m_Instance = new ReportingReferenceObjectFactory();
                return m_Instance;
            }
        }

        public ReportingReferenceObject CreateRefObject(ReportingEventType eventType)
        {
            return null;
        }

        // Create a Data Reference Object
        public ReportingReferenceObject CreateDataObject(ReportingDataType dataType)
        {
            ReportingReferenceObject tempObj = null;
            // Identify data object and throw an exception if not found
            switch (dataType)
            {
                case ReportingDataType.OlapReportData:  // Data objects for olap reports
                    tempObj = new OlapReportData();
                    break;
                case ReportingDataType.OlapGenericData: // Generic object for Olap queries
                    tempObj = new OlapGenericData();
                    break;
                default:
                    throw new Exception("Reference Object Factory: Invalid DataObject type");
            }
            return tempObj;
        }
    }
}