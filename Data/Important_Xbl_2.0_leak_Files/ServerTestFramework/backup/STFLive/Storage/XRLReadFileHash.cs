using System;
using System.Text;
using System.IO;
using System.Net;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Storage
{
	public class XRLReadFileHash : XRLPayload
	{
		public ushort		pathNameLen;
		public string		pathName;

		protected override string GetServiceName()
		{
			return "/stfd/ReadFileHash.ashx";
		}
		protected IPEndPoint stfd = new IPEndPoint(Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Address,
													Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Port);

		public IPEndPoint Server
		{
			get {return stfd;}
			set {stfd = value;}
		}
		public XRLReadFileHash()
		{
			// Tsunami: GlobalTitle and PerUserPerTitle
			// readFileHash is called by widget to get bannedDigest so it's datacenter call
			ServiceId=XOService.Storage;
		}
		public bool Execute(IPEndPoint Server, out XRLReadFileHashResponse Response)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(Server,reqStream);

			Response = null;
			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					Response = new XRLReadFileHashResponse();
					MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
					Response.ReadStream(respBuff);
					uRet = true;
				}
			}
			return uRet;
		}
	}

	public class XRLReadFileHashResponse : XRLPayload
	{
		[XRLPayloadFld(ArraySize=Constants.sizeHash)]
		public byte[]		clientHash;
	}
}