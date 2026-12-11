using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	public class XRLSetUserAccountStatus : XRLPayload
	{

		[XRLPayloadFld(IsUPuid=true)]
		public ulong userPuid=0;

		public int newTOS = 0;

		public int nameChangeRequired = 0;

		public DateTime suspendedUntil = DateTime.Now;

		public ushort totalDaysSuspended =0;

		public DateTime voiceBannedUntil = DateTime.Now;

		public ushort totalDaysVoiceBanned = 0;

		public uint billingAccountStatus=0;

		public uint ResetPassword = 0;


		protected override string GetServiceName()
		{
			return "/xuacs/setuseraccountstatus.ashx";
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}
	}
}
