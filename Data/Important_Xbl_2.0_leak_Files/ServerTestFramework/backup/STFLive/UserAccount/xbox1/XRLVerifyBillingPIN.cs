using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	///
	/// </summary>
	public class XRLVerifyBillingPIN : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong userPuid=0;

		[XRLPayloadFld(ArraySize=4)]
		public byte []pin = new byte[4];

		protected override string GetServiceName()
		{
			return "/xuacs/verifybillingpin.ashx";
		}

		public XRLVerifyBillingPIN()
		{
			pin[0]=1;
			pin[1]=1;
			pin[2]=1;
			pin[3]=1;
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}

		public void GetFrom(Owner owner)
		{
			string last=owner.GetLast4DigitsOfCC();
			pin[0]=(byte) (last[0]-'0');
			pin[1]=(byte) (last[1]-'0');
			pin[2]=(byte) (last[2]-'0');
			pin[3]=(byte) (last[3]-'0');
		}
	}
}
