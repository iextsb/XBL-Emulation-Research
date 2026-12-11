using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using ServerTestFramework;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	/// Summary description for XRLEnumerateEligible.
	/// </summary>

	[StructLayout(LayoutKind.Sequential)]
	public class XRLEnumerateEligible : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong       UserPUID             =0;
		public uint        TitleId              =XOn.DASH_TITLE_ID;
		public uint        ClientBuffer         =8192;
		public uint        Rating               =0;
		public DateTime    LastChangedDate      =DateTime.Now.AddYears(-2);
		public uint        OfferingType         =XOn.XONLINE_OFFERING_RENEWAL;
		public uint        BitFilter            =0xFFFFFFFF;
		public uint        DescriptionIndex     =0;
		public ushort      StartingIndex        =0;
		public ushort      MaxResults           =25;
		public ushort		LanguageId			=1; // en
		public ushort      VoucherLen           =0;
		public string      Voucher				=null;

		[WireInfo(Serialize=false)]
		public byte			Country=103;

		public override void WriteStream(BinaryWriter writer)
		{
			ManualSlotSetup=true;
			PopulateSlot(ref Slot);
			Slot.userFlag0&=0xFFFF00FF;
			Slot.userFlag0|=(uint)Country<<8;
			base.WriteStream(writer);
		}


		protected override string GetServiceName()
		{
			return "/xuacs/enumerateeligible.ashx";
		}

		static public void Dump(XRLEnumerateEligibleRecord []eligible)
		{
			foreach(XRLEnumerateEligibleRecord e in eligible)
			{
				Console.WriteLine("Eligible for "+e.offeringId+" ( 0x"+e.offeringId.ToString("X")+"), price "+e.currencyCode+" "+e.PriceWhole+"."+e.PriceFractional);
			}
		}

		public bool Execute(out XRLEnumerateEligibleHeader Head, out XRLEnumerateEligibleRecord []Details)
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Head, out Details);
		}

		public bool Execute(LiveServer sServer, out XRLEnumerateEligibleHeader Head, out XRLEnumerateEligibleRecord []Details)
		{
			return Execute(sServer.EPDefault, out Head, out Details);
		}

		public bool Execute(IPEndPoint endPoint, out XRLEnumerateEligibleHeader Head, out XRLEnumerateEligibleRecord []Details)
		{
			Head = new XRLEnumerateEligibleHeader();
			Details = null;

			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool bRet = InternalExecute(endPoint,reqStream);

			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == HResult.S_OK))
				{
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					Head.ReadStream( respBuff );

					Details = new XRLEnumerateEligibleRecord[Head.Records];
					for (int i=0; i<Details.Length; i++)
					{
						Details[i] = new XRLEnumerateEligibleRecord();
						Details[i].ReadStream( respBuff );
					}
				}
				else
					bRet=false;
			}
			return bRet;
		}
	}

	[StructLayout(LayoutKind.Sequential)]
	public class XRLEnumerateEligibleRecord : WireData
	{
		public short  RecordSize;
		public short  RecordIndex;
		public ulong  offeringId;
		public int    OfferingType;
		public int    BitFlags;
		public int    PackageSize;
		public int    InstallSize;
		public DateTime ActivationDate;
		public int    Rating;
		public short  OfferingFlags;
		public int    TitleSpecificDataLen;
		public int    pbTitleSpecificDataOffset;
		public byte[] TitleSpecificData;

		// Details

		public uint PriceWhole;
		public byte PriceFractional;
		public byte CurrencyFormat;
		[WireInfo(ArraySize=3)]
		public string currencyCode;
		public uint OfferingDetails;

	}

	[StructLayout(LayoutKind.Sequential)]
	public class XRLEnumerateEligibleHeader : WireData
	{
		public short    Records;
		public short    Flags;
		public DateTime LastChangedDate;
	}
}
