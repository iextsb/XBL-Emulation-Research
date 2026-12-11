using System;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Cron
{
	/// <summary>
	/// Summary description for XrlRemoveJob.
	/// </summary>
	public class XrlRemoveJobRequest:XRLPayload
	{
		public uint jobId;
		public uint titleId;

		protected override string GetServiceName()
		{
			return "/cron/removejob.ashx";
		}

		public override bool Execute()
		{
			return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.cron_int));
		}

	}
}
