using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	///
	/// </summary>
	public class XRLChangeGamerTag : XRLPayload
	{
		[XRLPayloadFld(IsMPuid=true)]		public ulong machinePuid=0x0005400000000000;
		[XRLPayloadFld(IsUPuid=true)]		public ulong userPuid=0;
											public ushort newTagLen=0;
											public string newTag="";
		[XRLPayloadFld(Serialize=false)]
		public byte []RespKey = new byte[16];


		protected override string GetServiceName()
		{
			return "/xuacs/changegamertag.ashx";
		}

		protected override void ReadResponse(MemoryStream respBuff)
		{
			int nread = respBuff.Read(RespKey, 0, 16);

			if(nread != 16)
			{
				throw new Exception("SetUserPin payload expects a 16 byte response from XUACS, nread: " + nread);
			}
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}
	}
}
