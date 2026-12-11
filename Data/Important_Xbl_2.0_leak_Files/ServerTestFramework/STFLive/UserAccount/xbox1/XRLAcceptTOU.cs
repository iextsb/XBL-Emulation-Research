using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	public class XRLAcceptTOU : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong userPuid = 0;

		[XRLPayloadFld(IsMPuid=true)]
		public ulong machinePuid = 0;

		public XRLAcceptTOU()
		{
		}

		public XRLAcceptTOU(ulong puid)
		{
			userPuid=puid;
		}


		protected override string GetServiceName()
		{
			return "/xuacs/accepttou.ashx";
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}

	}
}
