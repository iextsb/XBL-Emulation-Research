/*==========================================================================
 *
 *  cronwire.cs -- This module defines the wire protocol for cron service apis
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

using System;
using xonline.common.service;

namespace xonline.common.protocol 
{
    public class AddJobRequest : XRLObject2
    {
        public uint nameLen;             
        [WireInfo(SizeParam="nameLen")]        
        public string name;
        
        public uint titleId;
        
        public uint assemblyLen;
        [WireInfo(SizeParam="assemblyLen")]        
        public string assembly;
        
        public uint classLen;    
        [WireInfo(SizeParam="classLen")]        
        public string className;
    
        public uint argsLen;
        [WireInfo(SizeParam="argsLen")]        
        public string argsXml;
    
        public DateTime nextExec;
        public uint intervalSecs;
        public uint execCount;
        public uint timeoutSecs;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/cron/addjob.ashx";
            }
        }
    }

    public class AddJobResponse : XRLObject2
    {
        public int jobId;
    }

    
    public class RemoveJobRequest : XRLObject2
    {
        public int jobId;
        public uint titleId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/cron/removejob.ashx";
            }
        }
    }

    public class CronJobWire : XRLObject2
    {
        public int jobId;
        
        public uint nameLen;        
        [WireInfo(SizeParam="nameLen")]        
        public string name;
        
        public uint titleId;
        
        public uint assemblyLen;        
        [WireInfo(SizeParam="assemblyLen")]        
        public string assembly;
        
        public uint classLen;
        [WireInfo(SizeParam="classLen")]        
        public string className;
    
        public uint argsLen;        
        [WireInfo(SizeParam="argsLen")]        
        public string argsXml;
    
        public DateTime nextExec;
        public uint intervalSecs;
        public uint execCount;
        public uint timeoutSecs;
    
        public uint frontDoorLen;        
        [WireInfo(SizeParam="frontDoorLen")]        
        public string frontDoor;
    
    }

    public class GetJobRequest : XRLObject2
    {
        public int jobId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/cron/getjob.ashx";
            }
        }
    }
    
    
    public class GetJobResponse : CronJobWire
    {
    }

    public class FindJobsRequest : XRLObject2
    {
        public uint searchLen;
        
        [WireInfo(SizeParam="searchLen")]        
        public string search;
        

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/cron/findjobs.ashx";
            }
        }
    }
    
    
    public class FindJobsResponse : XRLObject2
    {
        public int jobCount;
                
        [WireInfo(SizeParam="jobCount")]        
        public CronJobWire[] jobs;
    }
    
    
    public class CronTimeWarpRequest : XRLObject2
    {
        public long offsetSeconds;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get
            {
                return "/cron/timewarp.ashx";
            }
        }
    }
}



