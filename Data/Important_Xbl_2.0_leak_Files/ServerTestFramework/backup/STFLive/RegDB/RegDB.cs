using System;
using System.Xml;
using System.Text.RegularExpressions;
using System.Data.SqlClient;
using ServerTestFramework;
using ServerTestFramework.Runner;
using ServerTestFramework.Utilities;
using ServerTestFramework.Utilities.AsyncUtils;

namespace ServerTestFramework.Reporting
{
    public enum LogFlags {Fail = 0, Pass = 1}

    public class RegDBSettings
    {
        public string []IpAddresses;
        public string DefaultIpAddress;
        public string BuildNumber;
        public string Iteration;

        public bool IsValid()
        {
            return DefaultIpAddress != "" && BuildNumber != "" && Iteration != "";
        }

        public void SaveToConfig(StfXmlDoc config)
        {
            XmlElement regEl = config.SelectSingleNode("/stf/config/regressiondb") as XmlElement;

            if(regEl != null)
            {
                regEl.SetAttribute("defaultip", DefaultIpAddress);
                regEl.SetAttribute("buildno", BuildNumber);
                regEl.SetAttribute("iteration", Iteration);
            }
        }

        public void LoadFromConfig(StfXmlDoc config)
        {
            XmlElement regEl = config.SelectSingleNode("/stf/config/regressiondb") as XmlElement;

            // ensure that we have a regression config element
            if(regEl == null)
            {
                XmlNode configNode = config.SelectSingleNode("/stf/config");
                if(configNode == null)
                {
                    configNode = config.DocumentElement.AppendChild(config.CreateElement("config"));
                }
                regEl = configNode.AppendChild(config.CreateElement("regressiondb")) as XmlElement;
            }

            // Get the default settings (these may have been populated by a previus run)
            DefaultIpAddress = regEl.GetAttribute("defaultip");
            BuildNumber = regEl.GetAttribute("buildno");
            Iteration = regEl.GetAttribute("iteration");


            // Get the list of all IP addresses under the regression element
            // make sure the default IP address shows up first
            XmlNodeList nlist = regEl.SelectNodes("ip");
            if(nlist.Count == 0)
            {
                IpAddresses = new string[1];
                IpAddresses[0] = DefaultIpAddress;
            }
            else
            {
                IpAddresses = new string[nlist.Count];
                if(DefaultIpAddress != "")
                {
                    IpAddresses[0] = DefaultIpAddress;
                }
    
                for (int i = 0; i < nlist.Count; i++)
                {
                    // Only add the IP address if it is not the default
                    if(nlist[i].InnerText != DefaultIpAddress)
                    {
                        IpAddresses[i] = nlist[i].InnerText;
                    }
                }
            }
        }
    }

    public class RegDB: IDisposable
    {
        //
        protected SqlConnection connection;

        private static RegDBReportDestination regDBLogger=null;
        private static object regDBLogLock=new object();

        //RegDB server that connected successfully
        static volatile string goodRegDBIP=null;

        protected string BuildNo;
        protected int IterationNo;
        protected string Environment;

        //
        public RegDB(string buildNo, int iterationNo)
        {
            connection = OpenSQLConnection();
            BuildNo = buildNo;
            IterationNo = iterationNo;
            Environment=Global.XEnv.GetEnv();

            Global.RO.Debug("RegDB: env={2}, buildNo={0}, iteration={1}", buildNo, iterationNo, Global.XEnv.GetEnv());

            //setup logging connection
            lock (regDBLogLock)
            {
                if (regDBLogger!=null)
                {
                    Global.RO.Debug("RegDB Logger instance already exists... removing old instance.");
                    ServerTestFramework.Report.GetRoot().RemoveReportDestination(regDBLogger);
                    regDBLogger=null;
                }

                regDBLogger=new RegDBReportDestination(buildNo, iterationNo, Global.XEnv.GetEnv());
                ServerTestFramework.Report.GetRoot().AddReportDestination(regDBLogger);
            }
        }

        public void Dispose()
        {
            if (regDBLogger!=null)
            {
                ServerTestFramework.Report.GetRoot().RemoveReportDestination(regDBLogger);
                regDBLogger=null;
                Global.RO.Debug("Stopped RegDB logging.");
            }
        }

        static object regDBConnectLock=new object();

        /// <summary>
        /// Asynchronously attempts to connect to all RegDB server IPs and returns as soon as a successful connection is made.
        /// Once one is found, the server name is cached so subsequent attempts return much quicker.
        /// </summary>
        public static SqlConnection OpenSQLConnection()
        {
            lock (regDBConnectLock)
            {
                //if we have a cached name that worked, try that one first
                if(goodRegDBIP!=null)
                {
                    try
                    {
                        SqlConnection c=new SqlConnection("Data Source=" + goodRegDBIP + ";Initial Catalog=regdb;user id=regression;password=regression");
                        c.Open();
                        return c;
                    }
                    catch
                    {
                        Global.RO.Debug("Cached connection failed, will retry all servers.");
                        goodRegDBIP=null;
                    }
                }

                //try all servers asynchronously
                RegDBSettings rds=new RegDBSettings();
                rds.LoadFromConfig(Global.Config);
                if (rds.IpAddresses.Length==0)
                {
                    throw new System.Exception("No RegDB server(s) specified in your config.");
                }

                Global.RO.Debug("Trying to connect to RegDB servers...");
                ParallelRunner.Status runStatus=ParallelRunner.RunAsync(OpenSQLConnectionWorker, (uint)rds.IpAddresses.Length, 256, rds.IpAddresses, 0);
                while (runStatus.IsStillRunning)
                {
                    if (goodRegDBIP!=null) break;
                    System.Threading.Thread.Sleep(50);
                }

                if (goodRegDBIP==null)
                {
                    Global.RO.Warn("Failed to connect to RegDB.");
                    throw new System.Exception("Could not connect to any RegDB server in your config.");
                }

                //connect to chosen server
                {
                    Global.RO.Debug("Using RegDB server: " + goodRegDBIP);
                    SqlConnection c=new SqlConnection("Data Source=" + goodRegDBIP + ";Initial Catalog=regdb;user id=regression;password=regression");
                    c.Open();
                    return c;
                }
            }
        }

        static object regDBOpenLock=new object();

        //helper for OpenSQLConnection to try a single connection
        private static void OpenSQLConnectionWorker(uint num, object obj)
        {
            string ip=((string[])obj)[num];

            try
            {
                SqlConnection c=new SqlConnection("Data Source=" + ip + ";Initial Catalog=regdb;user id=regression;password=regression");
                c.Open();
                lock (regDBOpenLock)
                {
                    if (goodRegDBIP==null) goodRegDBIP=ip;
                }
                c.Close();
            }
            catch //this connection didn't work; oh well.
            {
            }
        }

        //
        protected void Log(TestAction action, string suiteName, string groupName, string testName, string resultDetails, int bugID)
        {
            bool pass;

            if (resultDetails == null)
                resultDetails = "";

            switch(action)
            {
                case TestAction.Pass:
                    pass = true;
                    break;
                case TestAction.Fail:
                    pass = false;
                    break;
                default:
                    return;
            }

            SqlNonQuery("EXEC regdb..sp_InsertTestResults '" + 
                BuildNo + "', " + 
                IterationNo + ", '" + 
                suiteName + "', '" + 
                groupName + "', '" + 
                testName.Replace("'", "''") + "', '" + 
                testName.Replace("'", "''") + "', " +  // TODO-jrepp: this used to be description of the test
                (pass ? "1" : "0") + ", '" + 
                resultDetails.Replace("'", "''") + "', " + 
                bugID + ", " +
                Environment);
        }

        public void Pass(string suiteName, string groupName, string testName, string resultDetails, int bugID)
        {
            Log(TestAction.Pass, suiteName, groupName, testName, resultDetails, bugID);
        }

        public void Fail(string suiteName, string groupName, string testName, string resultDetails, int bugID)
        {
            Log(TestAction.Fail, suiteName, groupName, testName, resultDetails, bugID);
        }

        public void Start(string suiteName, string groupName, string testName, string resultDetails, int bugID)
        {
            Log(TestAction.Start, suiteName, groupName, testName, resultDetails, bugID);
        }


        protected void SqlNonQuery(string s)
        {
            lock (sqlLock)
            {
                new SqlCommand(s, connection).ExecuteNonQuery();
            }
        }

        private object sqlLock=new object();
    }
}
