using System;
using System.Collections.Generic;

using ServerTestFramework.LiveService;

namespace ServerTestFramework.Utilities
{
    /// <summary> Uses xmgmt remote output to generate a log-vault like directory for a component. </summary>
    public class FakeLogVault: IDisposable
    {
        /// <summary> Sets up creation of local files from xmgmtc output for a set of areas on all servers for an (xmgmt accessible) list of IPs.  If flushIntervalInSeconds is 0, flushing must be called manually. </summary>
        public FakeLogVault(string serverInterfaceName, string xmgmtComponentName, string []areas, string localPath, uint flushIntervalInSeconds)
        {
            System.Net.IPEndPoint []eps=ManagementListener.GetXmgmtEndPoints(serverInterfaceName);
            if (eps.Length==0)
            {
                throw new System.Exception("No servers found for interface: "+serverInterfaceName);
            }

            Startup(serverInterfaceName, eps, xmgmtComponentName, areas, localPath, flushIntervalInSeconds);
        }

        /// <summary> Sets up creation of local files from xmgmtc output for a set of areas on all servers for an (xmgmt accessible) interface.  If flushIntervalInSeconds is 0, flushing must be called manually. </summary>
        public FakeLogVault(System.Net.IPEndPoint []eps, string xmgmtComponentName, string []areas, string localPath, uint flushIntervalInSeconds)
        {
            Startup("", eps, xmgmtComponentName, areas, localPath, flushIntervalInSeconds);
        }

        private void Startup(string serverInterfaceName, System.Net.IPEndPoint []eps, string xmgmtComponentName, string []areas, string localPath, uint flushIntervalInSeconds)
        {
            if (localPath=="")
            {
                localPath=".\\";
            }
            else if (!localPath.EndsWith("\\"))
            {
                localPath+="\\";
            }
            System.IO.Directory.CreateDirectory(localPath);

            if (serverInterfaceName=="")
            {
                serverInterfaceName="IP";
            }

            interfaceName=serverInterfaceName;
            path=localPath;
            flushInterval=flushIntervalInSeconds;
            componentName=xmgmtComponentName;

            //start listening
            System.Net.IPEndPoint lastEP=null;
            try
            {
                foreach (string area in areas)
                {
                    foreach (System.Net.IPEndPoint ep in eps)
                    {
                        lastEP=ep;
                        ListeningEntry le=new ListeningEntry();
                        le.area=area;
                        le.ep=ep;
                        listeners.AddLast(le);

                        ManagementListener.Listen(ep, componentName, area, ListenerCallback);
                    }
                }
            }
            catch (Exception e)
            {
                Global.RO.Warn("FakeLogVault exception starting on "+lastEP+": "+e);

                Dispose();
                throw;
            }

            //start bg processing of logs
            if (flushIntervalInSeconds>0)
            {
                thread=ThreadMaker.CreateThread(ThreadProc);
                thread.Start();
            }
        }

        /// <summary> Stops collecting output and flushes anything remaining. </summary>
        public void Dispose()
        {
            //stop all inputs
            foreach (ListeningEntry le in listeners)
            {
                try
                {
                    ManagementListener.Stop(le.ep, componentName, le.area, ListenerCallback);
                }
                catch (System.Exception e)
                {
                    Global.RO.Warn("Exception trying to stop xmgmt listener at "+le.ep+" on "+componentName+" for area "+le.area+": "+e);
                }
            }

            //kill the thread
            running=false;
            if (thread!=null)
            {
                thread.Join();
            }

            //flush anything left
            FlushLogs();
        }

        /// <summary> Flushes all collected logs to files.  Returns the list of files that were written to.  </summary>
        public string[] FlushLogs()
        {
            System.DateTime now=System.DateTime.UtcNow;

            List<string> fileList=new List<string>();

            foreach (ListeningEntry le in listeners)
            {
                string fname=path+componentName+"_"+le.area+"_"+lastFlush.ToString("yyyy'-'mm'-'dd'+'hh'-'mm'-'ss")+".txt";

                lock (le.logLock)
                {
                    if (le.logLines.Count>0)
                    {
                        try
                        {
                            System.IO.StreamWriter sw=System.IO.File.AppendText(fname);
                            foreach (string line in le.logLines)
                            {
                                sw.WriteLine(line);
                            }
                            sw.Close();

                            fileList.Add(fname);
                        }
                        catch (System.Exception e)
                        {
                            Global.RO.Warn("FakeLogVault: Exception adding logline to file "+fname+": "+e);
                        }
                        finally
                        {
                            le.logLines.Clear();
                        }
                    }
                }
            }

            lastFlush=now;
            return fileList.ToArray();
        }

        //callback for when we receive data from the server
        private void ListenerCallback(ManagementListener.Datagram datagram)
        {
            if (datagram.Component.ToLower()!=componentName.ToLower())
            {
                Global.RO.Warn("FakeLogVault: Received xmgmt log from unexpected component.  Expected "+componentName+" but the log had "+datagram.Component);
                return;
            }

            //find the appropriate listener
            foreach (ListeningEntry le in listeners)
            {
                if (le.ep==datagram.RemoteEP && le.area.ToLower()==datagram.Area.ToLower())
                {
                    lock (le.logLock)
                    {
                        //rebuild the logline as it would appear on the server.
                        //TODO: Is there any way to get the server's view of the time on this?
                        string logline=System.DateTime.UtcNow.ToString("yyyy'/'MM'/'dd HH':'mm':'ss'.'fff");
                        logline+="|";
                        logline+=datagram.Text;
                        le.logLines.Add(logline);
                    }

                    return;
                }
            }

            Global.RO.Warn("FakeLogVault: Unhandled logline received: "+datagram);
        }

        //process loglines and dumps them to a file at the regular interval
        private void ThreadProc()
        {
            while (running)
            {
                if ((System.DateTime.UtcNow-lastFlush).TotalSeconds>flushInterval)
                {
                    FlushLogs();
                }

                System.Threading.Thread.Sleep(1000);
            }
        }

        private class ListeningEntry
        {
            public System.Net.IPEndPoint ep;
            public string area;

            public List<string> logLines=new List<string>();
            public object logLock=new object();
        };

        //settings:
        private string interfaceName;
        private string componentName;
        private string path;
        private uint flushInterval;
        private LinkedList<ListeningEntry> listeners=new LinkedList<ListeningEntry>();
        public DateTime lastFlush=System.DateTime.UtcNow;
        System.Threading.Thread thread=null;

        volatile bool running=true;
    };
}
