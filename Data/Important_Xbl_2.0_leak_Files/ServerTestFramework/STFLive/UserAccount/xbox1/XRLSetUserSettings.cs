using System;
using System.IO;
using System.Net;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	///
	/// </summary>
	public class XRLSetUserSettings : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true )] public ulong userPuid=0;
		public ushort userFlags=0;

		protected override string GetServiceName()
		{
			return "/xuacs/setusersettings.ashx";
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}
	}
}
