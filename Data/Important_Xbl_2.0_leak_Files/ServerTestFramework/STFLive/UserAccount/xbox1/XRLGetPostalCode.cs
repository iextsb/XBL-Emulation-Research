using System;
using System.IO;
using System.Net;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	/// Handles the UACS GetPostalCode API
	/// </summary>
	public class XRLGetPostalCode : XRLPayload
	{
		public class XRLGetPostalCodeResponseHead : XRLPayload
		{
			public byte matchCount   = 0;
		}

		public byte countryId    = 0;
		public ushort postalCodeLen = 0;
		public string postalCode = string.Empty;

		protected int	HitsReturned=0;			// Used for dumping info

		protected override string GetServiceName()
		{
			return "/xuacs/getpostalcode.ashx";
		}

		public int Execute(out XRLGetPostalCodeResponse []codes)
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out codes);
		}

		public int Execute(LiveServer sServer, out XRLGetPostalCodeResponse []Items)
		{
			return Execute(sServer.EPDefault, out Items);
		}

		public int Execute(IPEndPoint endPoint, out XRLGetPostalCodeResponse []Items)
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			Items=null;
			HitsReturned = -1;
			bool bRet = InternalExecute(endPoint, reqStream);

			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == HResult.S_OK))
				{
					XRLGetPostalCodeResponseHead Head = new XRLGetPostalCodeResponseHead();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					Head.ReadStream( respBuff );

					Items = new XRLGetPostalCodeResponse[Head.matchCount];
					for (int i=0; i<Head.matchCount; i++)
					{
						Items[i] = new XRLGetPostalCodeResponse();
						Items[i].ReadStream( respBuff );
					}
					HitsReturned = (int) Head.matchCount;
				}
			}

			return HitsReturned;
		}

		public XRLGetPostalCode()
		{
		}
	}

	public class XRLGetPostalCodeResponse : XRLPayload
	{
		public ushort postalCodeLen = 0;
		public string postalCode    = String.Empty;

		public ushort provinceLen    = 0;
		public string province      = String.Empty;

		public ushort cityLen        = 0;
		public string city          = String.Empty;

		public ushort streetLen      = 0;
		public string street        = String.Empty;
	}
}
