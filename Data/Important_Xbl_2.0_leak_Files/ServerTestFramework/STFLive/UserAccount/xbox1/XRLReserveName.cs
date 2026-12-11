using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	public class XRLReserveResponseHead : XRLPayload
	{
		public ushort NameCount   = 0;
	}

	public class XRLReserveResponseItem : XRLPayload
	{
		public ushort	cbName;

		[XRLPayloadFld(SizeParam="cbName")]
		public string	Name;

	}

	public class XRLReserveName : XRLPayload
	{
		[XRLPayloadFld(IsMPuid=true )] public ulong MachinePuid;
		public byte CountryId;
		public ushort MaxAltNames;
		public ushort cbGamerName;
		[XRLPayloadFld(SizeParam="cbGamerName")] public string GamerName;


		public XRLReserveName()
		{
			CountryId=103;
			MaxAltNames=5;
		}

		protected override string GetServiceName()
		{
			return "/xuacs/reservename.ashx";
		}

		public ulong Create( out XRLReserveResponseHead Head, out XRLReserveResponseItem []Items )
		{
			return Create(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Head, out Items);
		}

		public ulong Create(LiveServer sServer, out XRLReserveResponseHead Head, out XRLReserveResponseItem []Items)
		{
			return Create(sServer.EPDefault, out Head, out Items);
		}

		public ulong Create(IPEndPoint endPoint, out XRLReserveResponseHead Head, out XRLReserveResponseItem []Items)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			Head=null;
			Items=null;

			ulong uRet = 0;
			bool bRet=InternalExecute(endPoint, reqStream);

			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == HResult.XONLINE_S_ACCOUNTS_NAME_TAKEN) )
				{
					Head = new XRLReserveResponseHead();
					MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
					Head.ReadStream( respBuff );

					Items = new XRLReserveResponseItem[Head.NameCount];
					for (int i=0; i<Head.NameCount; i++)
					{
						Items[i] = new XRLReserveResponseItem();
						Items[i].ReadStream( respBuff );
					}
					uRet = Head.NameCount;
				}
			}

			return uRet;
		}

	}
}
