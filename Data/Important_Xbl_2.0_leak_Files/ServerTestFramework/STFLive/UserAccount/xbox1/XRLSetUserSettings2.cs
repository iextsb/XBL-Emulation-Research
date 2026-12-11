using System;
using System.IO;
using System.Net;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	/// Executes the SetUserSettings2 API
	/// </summary>
	public class XRLSetUserSettings2 : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong userPuid=0;

		public ushort userTier = 0;

		public ushort userFlags = 0;

		[WireInfo(ArraySize=UserPrivileges.XONLINE_PRIVILEGE_DWORD_LENGTH)]
		public uint[] userPrivileges;

		protected override string GetServiceName()
		{
			return "/xuacs/setusersettings2.ashx";
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}
	}
}
