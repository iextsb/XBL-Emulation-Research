//handles sorting a Report output into which test case it belongs to, and accessing that information later

using System;

namespace ServerTestFramework
{
    public class TestCaseReports: Report.Destination
    {
        //handle output from the Report object (should be attached to Root)
        public void Log(uint level, string path, string message, string testName, System.DateTime date)
        {
            //add to output
            string logString=Report.FormatLogLine(date,level,path,message) + "\n";

            string tableKey=testName;
            lock (logLock)
            {
                if (!storedLogs.ContainsKey(tableKey)) //not in table
                {
                    storedLogs.Add(tableKey, logString);
                }
                else //already in table
                {
                    storedLogs[tableKey]+=logString;
                }

                //TODO: A true circular buffer would be ideal here.  C# makes that hard though.
                //cap the storage for a single test to 64KB
                const int MAX_TESTDATA_LEN=1024*64;

                int slen=storedLogs[tableKey].Length;
                if (slen>MAX_TESTDATA_LEN)
                {
                    int numExtra=slen-MAX_TESTDATA_LEN;

                    storedLogs[tableKey]=storedLogs[tableKey].Substring(numExtra,MAX_TESTDATA_LEN);
                }
            }
        }

        //get all the output for a specific test case
        public static string GetCaseOutput(string testName)
        {
            string logString;
            string tableKey=testName;
            lock (logLock)
            {
                try
                {
                    logString=storedLogs[tableKey];
                }
                catch
                {
                    logString="";
                }
            }
            return logString;
        }

        //clears all stored log output
        public static void ClearOutput()
        {
            lock (logLock)
            {
                storedLogs.Clear();
            }
        }

        // --

        //locks
        private static object logLock=new object();

        //the stored output, sorted by test case
        private static System.Collections.Generic.Dictionary<string,string> storedLogs=new System.Collections.Generic.Dictionary<string,string>();
    };

} //namespace ServerTestFramework
