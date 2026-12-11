using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	///
	/// </summary>
	public class SetUserPIN : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong UserPuid=0;
		[XRLPayloadFld(ArraySize=4)]
		public byte []NewPin = new byte[4];

		[XRLPayloadFld(Serialize=false)]
		public byte []RespKey = new byte[16];

		public SetUserPIN()
		{
			for (int i=0; i<NewPin.Length; i++)
				NewPin[i]=0;
		}

		protected override string GetServiceName()
		{
			return "/xuacs/setuserpin.ashx";
		}

		protected override void ReadResponse(MemoryStream respBuff)
		{
			int nread = respBuff.Read(RespKey, 0, 16);

			if(nread != 16)
			{
				throw new Exception("SetUserPin payload expects a 16 byte response from XUACS, nread: " + nread);
			}
		}

		public override bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}
	}
}
