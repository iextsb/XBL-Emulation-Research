
using System;
using System.Diagnostics;

namespace ServerTestFramework.Utilities
{
    public class DebugOutputReportDestination : InfiniteLifetimeMarshalByRefObject, Report.Destination
    {
        // Implemented from Report.Destination
        public void Log(uint level, string path, string message, string testName, System.DateTime date)
        {
            string strLogLine = String.Format("[{0}] [{1}]: {2}",
                    date.ToString(),
                    path,
                    message);
            Debug.WriteLine(strLogLine);
        }
    }
}
