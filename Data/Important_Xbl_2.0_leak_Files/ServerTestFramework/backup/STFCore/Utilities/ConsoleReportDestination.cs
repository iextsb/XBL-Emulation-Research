using System;

namespace ServerTestFramework.Utilities
{
    public class ConsoleReportDestination : Report.Destination
    {
        public void Log(uint level, string path, string message, string testName, System.DateTime date)
        {
            string logLine=Report.FormatLogLine(date, level,path,message) + "\n";

            switch(level)
            {
                case Report.DEBUG:
                    ConsoleX.Write(CC.GRAY, logLine);
                    break;
                case Report.INFO:
                    ConsoleX.Write(CC.WHITE, logLine);
                    break;
                case Report.WARN:
                    ConsoleX.Error(CC.YELLOW, logLine);
                    break;
                case Report.ERROR:
                    ConsoleX.Error(CC.RED, logLine);
                    break;
                case Report.FATAL:
                    ConsoleX.Error(CC.PINK, logLine);
                    break;
                case Report.SUCCESS:
                    ConsoleX.Write(CC.GREEN, logLine);
                    break;
                default:
                    ConsoleX.Write(CC.PINK, logLine);
                    break;
            }
        }
    }
}
