using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.Runner;
using System.Data.SqlClient;

namespace ServerTestFramework.Reporting
{
    //passes stf output to the RegDB
    public class RegDBReportDestination: Report.Destination
    {
        public RegDBReportDestination(string buildNo, int iterationNo, string targetEnvironment)
        {
            sqlCon=RegDB.OpenSQLConnection();

            buildNumber = buildNo;
            iteration = iterationNo;
            environment = targetEnvironment;

            Global.RO.Debug("RegDBLog: buildNo: {0}, iteration: {1}, env: {2}", buildNo, iterationNo, environment);
        }

        //Report Destination output
        public void Log(uint level, string path, string message, string testName, System.DateTime date)
        {
            if (disableOutput || sqlCon==null || message.Length==0)
            {
                return;
            }

            //hack up the testName into the old suite/group/case, since RegDB doesn't yet understand arbitrary trees.
            string []parts=testName.Split(new char[]{'.'});
            string suiteName="_";
            string groupName="_";
            string caseName="_";
            if (parts.Length>=1) suiteName=parts[0];
            if (parts.Length>=2) groupName=parts[1];
            if (parts.Length>=3) caseName=parts[2];
            for (int i=3; i<parts.Length; ++i)
                caseName+="."+parts[i];

            //Do the log
            try
            {
                string query="EXEC regdb..[sp_RegDB_AddLog] '" + 
                    buildNumber + "', '" + 
                    iteration + "', '" + 
                    environment + "', '" + 
                    suiteName + "', '" + 
                    groupName + "', '" + 
                    caseName.Replace("'", "''") + "', '" + 
                    level + "', '" + 
                    message.Replace("'", "''") + "'";

                //execute the stored proc to log it
                lock (sqlLock)
                {
                    new SqlCommand(query, sqlCon).ExecuteNonQuery();
                }
            }
            catch (System.Exception e)
            {
                //temporarily disable logging to RegDB for this thread so that we can safely output to other destinations still
                try
                {
                    disableOutput=true;
                    Global.RO.Warn("Error logging output to RegDB.  The logline has been dropped.  Exception: " + e.Message);
                }
                finally
                {
                    disableOutput=false;
                }
            }
        }

        //records whether this thread's output is temporarily disabled
        [System.ThreadStatic]
        private static bool disableOutput=false;

        //sql stuff
        private SqlConnection sqlCon=null;
        private object sqlLock=new object();

        //version stuff
        private string environment;
        private string buildNumber;
        private int iteration;
    }
};
