using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Linq;

using xonline.common.config;

using ServerTestFramework;

namespace ServerTestFramework.LiveService
{
    /// <summary>
    /// This class, given a component, and a call to GetLogs, will provide server applogs for a given time range. 
    /// If you want to add additional folders to pull from for a component, check out the GetComponentFolderNames method.
    /// </summary>
    public class AppLogReader
    {
        private string componentName;

        /// <summary>
        /// Standard constructor, takes a component name.
        /// </summary>
        /// <param name="componentName"></param>
        public AppLogReader(string componentName)
        {
            if (String.IsNullOrEmpty(componentName))
                throw new ArgumentException("Component name must not be null or empty.");
            this.componentName = componentName;
        }

        /// <summary>
        /// After the object has been initialized against a specific component, this method grabs logs from the servers 
        /// associated with that component, filtering only the files and lines beginning with sTime and ending with eTime.
        /// Times should be in UTC to match the server log times. If not, they will be converted to UTC using DateTime.ToUniversalTime
        /// </summary>
        /// <param name="sTimeUtc"></param>
        /// <param name="eTimeUtc"></param>
        /// <returns></returns>
        public List<ServerAppLogs> GetLogs(DateTime sTime, DateTime eTime)
        {
            sTime = sTime.ToUniversalTime();
            eTime = eTime.ToUniversalTime();
            List<ServerAppLogs> compiledLogs = new List<ServerAppLogs>();
            IPEndPoint[] ipEps = ManagementListener.GetXmgmtEndPoints(componentName);            

            foreach (IPEndPoint ipEp in ipEps)
            {
                List<FileInfo> logFiles = GetLogFiles(ipEp);

                //From the full list of matching logfiles, select only the ones with a lastwritetime greater than or equal 
                //to the start time-1 hour, and a creation time earlier than the end time +1 hour. +- 1 hour added for edge 
                //cases where certain logs seem to be written out with inaccurate creation, modified and last accessed time stamps.
                //+-1 gives it a little room for error.
                var files = from lf in logFiles
                            where lf.LastWriteTimeUtc >= sTime.AddHours(-1) && lf.CreationTimeUtc <= eTime.AddHours(1)
                            orderby lf.LastWriteTime ascending
                            select lf;

                //For now we're just grabbing the address, this could be a machine name later if we want it.
                ServerAppLogs saLogs = new ServerAppLogs(componentName, ipEp.Address.ToString());
                
                foreach (FileInfo f in files)
                {
                    string[] logLines = ReadAllLines(f.FullName, sTime, eTime);
                    saLogs.AddLines(logLines);
                }

                compiledLogs.Add(saLogs);                    
            }

            return compiledLogs;
        }

        /// <summary>
        /// Gets the log files that we need to go over for a given component.
        /// </summary>
        /// <param name="ipEp"></param>
        /// <returns></returns>
        private List<FileInfo> GetLogFiles(IPEndPoint ipEp)
        {
            List<FileInfo> files = new List<FileInfo>();
            string[] componentFolderNames = GetComponentFolderNames();                        
            string logroot = Global.XEnv.GetSetting("setup_logroot");

            foreach (string cfn in componentFolderNames)
            {
                string configPath = String.Format(@"\\{0}\{1}\app\{2}", ipEp.Address, logroot.Replace(":", "$"), cfn);
                DirectoryInfo dInfo = new DirectoryInfo(configPath);
                files.AddRange(dInfo.GetFiles("*.log", SearchOption.AllDirectories));
            }           
            
            return files;
        }
        
        /// <summary>
        /// Maps a component to a folder name(s)
        /// </summary>
        /// <returns></returns>
        private string[] GetComponentFolderNames()
        {
            string[] res;
            switch (componentName)
            {
                case "sgsvc":
                    res = new string[] {"SG"};
                    break;
                case "kdcsvc":
                    res = new string[] { "xkdc", "XMACS", "ASkdc" };
                    break;
                default:
                    //Managed components follow this scheme for the most part.
                    res = new string[] { componentName };
                    break;
            }
            return res;
        }

        /// <summary>
        /// File.ReadAllLines yells when XomLogging is actively still writing to a file (a common case).
        /// Plus we want to filter on the timestamp.
        /// </summary>
        /// <param name="path"></param>
        /// <param name="sTime"></param>
        /// <param name="eTime"></param>
        /// <returns></returns>
        private string[] ReadAllLines(string path, DateTime sTime, DateTime eTime)
        {
            List<String> lines = new List<string>();
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader sr = new StreamReader(fs))
            {                
                while (!sr.EndOfStream)
                {
                    string line = sr.ReadLine();
                    if (!String.IsNullOrEmpty(line))
                    {
                        DateTime parsedTime;
                        int dtLen = line.IndexOf("|");
                        if (dtLen < 0)
                            dtLen = line.Length;

                        if (DateTime.TryParse(line.Substring(0, dtLen), out parsedTime))
                        {
                            if (parsedTime > eTime)
                                break;

                            if (parsedTime >= sTime)
                                lines.Add(line);
                        }
                    }
                }                
            }                        

            return lines.ToArray();
        }
    }

    /// <summary>
    /// Server applog data for a single machine.
    /// </summary>
    public class ServerAppLogs
    {
        public string serverName { get; protected set; }
        public string componentName { get; protected set; }
        public List<string> LogLines { get; protected set; }


        public ServerAppLogs(string componentName, string serverName)
        {
            this.componentName = componentName;
            this.serverName = serverName;
            this.LogLines = new List<string>();
        }

        public void AddLines(IEnumerable<string> logLines)
        {
            this.LogLines.AddRange(logLines);
        }
    }
}
