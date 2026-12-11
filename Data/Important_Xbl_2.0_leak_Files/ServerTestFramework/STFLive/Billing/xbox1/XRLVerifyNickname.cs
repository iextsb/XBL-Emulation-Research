using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
	/// <summary>
	/// Summary description for XRLVerifyNickname.
	/// </summary>
	public class XRLVerifyNickname: XRLPayload
	{
		public short NameLen                =0;
		public string Name                  ="";

		protected override string GetServiceName()
		{
			return "/xbos/VerifyNickname.ashx";
		}

		public override string GetDumpString()
		{
			string outputString = "Nickname: '"+Name+"' " + base.GetDumpString();
			return outputString;
		}

		public override bool Execute()
		{
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_base_subscription));
		}

		public bool Execute(byte[] nickname )
		{
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_base_subscription), nickname);
		}

		public bool Execute(LiveServer server, byte[] nickname)
		{
			return Execute(server.EPDefault, nickname);
		}

		public bool Execute(IPEndPoint endPoint, byte[] nickname )
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			BinaryWriter writer= new BinaryWriter(reqStream);

			writer.Write((short)nickname.Length);
			writer.Write(nickname, 0, nickname.Length);

			bool uRet = false;
			bool bRet=InternalExecute(endPoint, reqStream);

			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					uRet=true;
				}
			}

			return uRet;
		}

		public XRLVerifyNickname()
		{
			//
			// TODO: Add constructor logic here
			//
		}
	}
}
