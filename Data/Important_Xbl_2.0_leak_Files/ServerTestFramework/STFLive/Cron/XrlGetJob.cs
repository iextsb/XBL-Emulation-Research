using System;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Cron
{
	/// <summary>
	/// Summary description for XrlGetJob.
	/// </summary>
	public class XrlGetJobRequest:XRLPayload
	{
		public uint jobId;
		public XrlGetJobResponse Response;

		protected override string GetServiceName()
		{
			return "/cron/getjob.ashx";
		}
		
		public override bool Execute()
		{
			return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.cron_int));
		}
		protected override void ReadResponse(System.IO.MemoryStream responseStream)
		{
			Response=new XrlGetJobResponse();
			Response.ReadStream(responseStream);
		}
	}

	public class XrlGetJobResponse:WireData
	{
		public XrlCronJobData job;
	}

}
