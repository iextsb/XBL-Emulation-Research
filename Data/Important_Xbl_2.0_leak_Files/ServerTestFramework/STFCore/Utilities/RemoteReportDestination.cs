using System;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// This is a simple pass-through destination so that the destination and/or the report 
    /// object don't have to marshal their own parameters.
    /// </summary>
    public class RemoteReportDestination : InfiniteLifetimeMarshalByRefObject, ServerTestFramework.Report.Destination
    {
        private Report _Root;

        public RemoteReportDestination()
        {
            _Root = Report.GetRoot();
        }

        public void ClearLine()
        {
        }

        public void Log(uint level, string path, string message, string testName, System.DateTime date)
        {
            //_Root.Log(level, message);
        }
    }
}
