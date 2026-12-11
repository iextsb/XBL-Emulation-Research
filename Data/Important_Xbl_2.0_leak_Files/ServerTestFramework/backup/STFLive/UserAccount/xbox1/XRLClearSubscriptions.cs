using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	public class XRLClearSubscriptions : XRLPayload
	{
		[XRLPayloadFld(IsMPuid=true)]
		public ulong machinePuid = 0;

		protected override string GetServiceName()
		{
			return "/xuacs/clearsubscriptions.ashx";
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}

	}
}
