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
	public class XRLVerifyVoucherGetOffer : XRLPayload
	{
		public byte countryId=103;
		public ushort voucherLen=0;
		public string voucher="";

		protected override string GetServiceName()
		{
			return "/xuacs/verifyvouchergetoffer.ashx";
		}

		public bool Execute(out XRLVerifyVoucherGetOfferResponse resp)
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out resp);
		}

		public bool Execute(LiveServer sServer, out XRLVerifyVoucherGetOfferResponse resp)
		{
			return Execute(sServer.EPDefault, out resp);
		}

		public bool Execute(IPEndPoint endPoint, out XRLVerifyVoucherGetOfferResponse resp)
		{
			resp = new XRLVerifyVoucherGetOfferResponse();

			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool bRet = InternalExecute(endPoint,reqStream);

			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == HResult.S_OK))
				{
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					resp.ReadStream( respBuff );
				}
				else
					bRet=false;
			}
			return bRet;
		}
	}

	public class XRLVerifyVoucherGetOfferResponse : XRLPayload
	{
		public ulong offerId;
	}
}
