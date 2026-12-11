
using System;

namespace ServerTestFramework.STFLive.Reporting
{
    public class Cleanser : IReportingComponent
    {
        private string m_ComponentName;

        // TODO: Add cleanser connection TCP class (Should be located in a common library)

        public Cleanser(string serverName)
        {
            m_ComponentName = serverName;
        }

        /// <summary>
        /// What server you are dealing with
        /// </summary>
        public ReportingMachines ComponentType
        {
            get
            {
                return ReportingMachines.Cleanser;
            }
        }

        /// <summary>
        /// The name of the server you are dealing with
        /// </summary>
        public string ComponentName
        {
            get
            {
                return m_ComponentName;
            }
        }

        /// <summary>
        /// API to inject an event
        /// </summary>
        /// <param name="type"></param>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public string InjectEvent(ReportingEventType type, out ReportingReferenceObject reportingRefObject)
        {
            reportingRefObject = null;
            // TODO: Check valid event types for this class
            //          Throw if not supported
            //       Grab the instance from the factory
            //       Generate that event type
            //       Make the associated calls to the cleanser
            //       Fill in the event data structure
            //       Return
            return "";
        }

        /// <summary>
        /// API that injects the next event in a series of events
        /// </summary>
        /// <param name="type"></param>
        /// <param name="reportingRefObject"></param>
        /// <returns></returns>
        public string InjectNextEvent(ReportingEventType type, ref ReportingReferenceObject reportingRefObject)
        {
            // TODO: Check valid next event types for this class
            //          Throw if not supported
            //       Make the associated calls to the cleanser
            //       Update the event data structure
            //       Return
            return "";
        }
        /// <summary>
        /// Gets a performance counter that is an integer
        /// </summary>
        /// <param name="Counter"></param>
        /// <returns></returns>
        public int GetIntPerformanceCounter(string Counter)
        {
            // TODO: Check that this server has this counter (use common code)
            //       Query the counter
            //       Return the value
            return 0;
        }
        /// <summary>
        /// Gets a performance counter that is a floating point number
        /// </summary>
        /// <param name="Counter"></param>
        /// <returns></returns>
        public float GetFloatPerformanceCounter(string Counter)
        {
            // TODO: Check that this server has this counter (use common code)
            //       Query the counter
            //       Return the value
            return 0.0f;
        }
    }
}