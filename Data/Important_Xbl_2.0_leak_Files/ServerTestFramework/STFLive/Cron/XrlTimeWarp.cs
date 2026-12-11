using System;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Cron
{
	/// <summary>
	/// Summary description for XrlTimeWarp.
	/// </summary>
	public class XrlTimeWarp:XRLPayload
	{
		public long offsetSeconds=0;

		protected override string GetServiceName()
		{
			return "/cron/timewarp.ashx";
		}

		public override bool Execute()
		{
			return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.cron_int));
		}
	}
}
