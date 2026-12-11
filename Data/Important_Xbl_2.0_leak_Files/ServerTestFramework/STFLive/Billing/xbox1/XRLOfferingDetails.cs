using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
	/// <summary>
	/// Summary description for XRLOfferingDetails.
	/// </summary>
	public class XRLOfferingDetails:XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong      UserPuid             =0;
		[XRLPayloadFld(IsMPuid=true)]
		public ulong      MachineId            =0;
		[XRLPayloadFld(IsTitleId=true)]
		public uint       TitleId              =0;
		public ulong      OfferId              =0;
		public int        DescriptionIndex     =0;
		public short      LanguageId            =3;

		[XRLPayloadFld(Serialize=false)]
		public XRLOfferingDetailsResp Resp;

		public XRLOfferingDetails()
		{
			//
			// TODO: Add constructor logic here
			//
		}

		protected override string GetServiceName()
		{
			return "/xbos/OfferingDetails.ashx";
		}

		protected override void ReadResponse(MemoryStream respBuff)
		{
			Resp = new XRLOfferingDetailsResp();
			Resp.ReadStream( respBuff );
		}

		public override bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering));
		}

	}

	public class XRLOfferingDetailsResp : XRLPayload
	{
		public uint   Instances                 =0;
		public uint   WholePart;
		public byte   FractionalPart;
		public byte   CurrencyFormat;
		[WireInfo(ArraySize=3)]
		public string ISOCode;
		public uint   OfferingDetails;
		public uint   BlobLen= 0;
		public byte[] Blob;
	}
}
