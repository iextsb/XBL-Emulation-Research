using System;
using System.Threading;
using System.Collections.Specialized;

//using Microsoft.SqlServer.Management.Common;
using Microsoft.SqlServer.Management.Smo;
using Microsoft.SqlServer.Management.Smo.Agent;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.STFLive;

using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// 
    /// </summary>
    public class SSISJob : ReportingJob
    {        
/*
        /// <summary>
        /// Execute ssis job
        /// </summary>
        /// <returns>The constructed SQL script to execute the job</returns>
        public override JobExecutionStatus InvokeJob()                
        {
            StartTime = DateTime.Now;
            
            Server        ssisServer;
            //ServerConnection ssisServerConn;
            JobServer   jobSrvSSIS;
            Microsoft.SqlServer.Management.Smo.Agent.Job             jobSSIS=null;

            ssisServer = new Server(ServerName);
            jobSrvSSIS = ssisServer.JobServer;

            jobSSIS = jobSrvSSIS.Jobs[JobName];
            
            if(jobSSIS != null)
            {
                jobSSIS.Start();
                while(true)
                {
                    Thread.Sleep(1000);

                    jobSSIS.Refresh();
                    if(jobSSIS.CurrentRunStatus ==   JobExecutionStatus.Idle)
                        break;
                }
            }

            RunningTime  = DateTime.Now.Subtract(StartTime);
            Completed = true;
            
            return jobSSIS.CurrentRunStatus;
        }
*/        
    }
   
}
