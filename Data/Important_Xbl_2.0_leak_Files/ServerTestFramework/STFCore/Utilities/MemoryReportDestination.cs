using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using ServerTestFramework;
using ReportLine = ServerTestFramework.Report.ReportLine;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Used to just keep track of loglines in memory, on a List of ReportLine objects.
    /// </summary>
    public class MemoryReportDestination : InfiniteLifetimeMarshalByRefObject, Report.BulkDestination
    {
        public List<ReportLine> _LogLines = new List<ReportLine>();

        public List<ReportLine> LogLines
        {
            get
            {
                lock (_LogLines)
                {
                    return new List<ReportLine>(_LogLines.ToArray());
                }
            }
        }

        public void ClearLogLines()
        {
            lock (_LogLines)
            {
                _LogLines.Clear();
            }
        }

        public MemoryReportDestination()
        {
        }

        ~MemoryReportDestination()
        {
            ClearLogLines();
        }

        // Implemented from Report.Destination
        public void Log(uint level, string path, string message, string testName, System.DateTime date)
        {
            lock (_LogLines)
            {
                _LogLines.Add(new ReportLine(level, path, message, testName, date));
            }
        }

        // Implemented from Report.BulkDestination
        public void LogBulk(LinkedList<ReportLine> lines)
        {
            lock (_LogLines)
            {
                _LogLines.AddRange(lines);
            }
        }
    }
}
