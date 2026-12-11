using System;
using System.IO;
using System.Text.RegularExpressions;

namespace ServerTestFramework.Utilities
{
    public class FileReportDestination : InfiniteLifetimeMarshalByRefObject, Report.BulkDestination
    {
        /// <summary> After this many bytes have been written to the file, an error will be written to the file and logging will be stopped.  -1 means no limit. </summary>
        public long OutputLimitInBytes=-1;

        private long bytesProcessedTotal=0;
        string _Filename;
        StreamWriter _LogFile=null;
        object streamLock=new object();

        private void Initialize(string filename)
        {
            _Filename = filename;

            // If the path specified for this filename doesn't exist, we need to create it.
            Match m = new Regex(@"^(.+)\\(.+)$").Match(filename);
            string pathName = ".";
            if (m.Success)
                pathName = m.Groups[1].Value;
            Directory.CreateDirectory(pathName);

            // This creates the file if it doesn't exist, but not the directory.
            _LogFile = File.AppendText(_Filename);

            string testName;
            ThreadTracker.GetTest(out testName);
            Log(Report.INFO, "", _Filename + ": stream opened for logging", testName, System.DateTime.Now);
        }

        public FileReportDestination(string filename)
        {
            Initialize(filename);
        }

        public FileReportDestination(string path, string filename, DateTime dt)
        {
            string fullName = String.Format(path + "\\{0}-{1}-{2}-{3}-{4}-{5}-{6}.txt",
                new object[]{
                                filename,
                                dt.Year,
                                dt.Month,
                                dt.Day,
                                dt.Hour,
                                dt.Minute,
                                dt.Second
                            });
            Initialize(fullName);
        }

        ~FileReportDestination()
        {
            Close();
        }

        // Implemented from Report.Destination
        public void Log(uint level, string path, string message, string testName, System.DateTime date)
        {
            lock (streamLock)
            {
                if (_LogFile==null)
                {
                    return;
                }

                WriteSingleLine(level, path, message, testName, date);
                _LogFile.Flush();
            }
        }

        // Implemented from Report.BulkDestination
        public void LogBulk(System.Collections.Generic.LinkedList<Report.ReportLine> lines)
        {
            lock (streamLock)
            {
                if (_LogFile==null)
                {
                    return;
                }

                foreach (Report.ReportLine line in lines)
                {
                    WriteSingleLine(line.Level, line.Path, line.Message, line.TestName, line.Date);
                }

                _LogFile.Flush();
            }
        }

        private void WriteSingleLine(uint level, string path, string message, string testName, System.DateTime date)
        {
            string output=Report.FormatLogLine(date, level, path, message)+"\r\n";

            long prevBytesProcessedTotal=bytesProcessedTotal;
            bytesProcessedTotal+=output.Length;
            if (OutputLimitInBytes!=-1 && prevBytesProcessedTotal<OutputLimitInBytes && bytesProcessedTotal>=OutputLimitInBytes)
            {
                output="[Output limit reached.  No more will be logged.]\r\n";
            }
            else if (OutputLimitInBytes!=-1 && bytesProcessedTotal>=OutputLimitInBytes)
            {
                return;
            }

            _LogFile.Write(output);
        }

        public void Close()
        {
            lock (streamLock)
            {
                if (_LogFile!=null)
                {
                    try
                    {
                        _LogFile.Flush();
                        _LogFile.Close();
                    }
                    catch {}

                    _LogFile=null;
                }
            }
        }
    }
}
