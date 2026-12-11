using System;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Cron
{
	/// <summary>
	/// Summary description for XrlFindJobs.
	/// </summary>
	public class XrlFindJobsRequest:XRLPayload
	{
		public uint searchLen;
		public string search;
		public XrlFindJobsResponse Response;

		protected override string GetServiceName()
		{
			return "/cron/findjobs.ashx";
		}

		public override bool Execute()
		{
			return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.cron_int));
		}

		protected override void ReadResponse(System.IO.MemoryStream responseStream)
		{
			Response=new XrlFindJobsResponse();
			Response.ReadStream(responseStream);
		}
	}

	public class XrlFindJobsResponse:WireData
	{
		public uint jobsLen;
		public XrlCronJobData []jobs;
	}

	public class XrlCronJobData:WireData
	{
		public uint jobId;

		public uint nameLen;
		public string name;

		public uint titleId;

		public uint assemblyLen;
		public string assembly;

		public uint classNameLen;
		public string className;

		public uint argsXmlLen;
		public string argsXml;

		public ulong nextExec;
		public uint intervalSecs;
		public uint execCount;
		public uint timeoutSecs;

		public uint frontDoorLen;
		public string frontDoor;
	}
}
