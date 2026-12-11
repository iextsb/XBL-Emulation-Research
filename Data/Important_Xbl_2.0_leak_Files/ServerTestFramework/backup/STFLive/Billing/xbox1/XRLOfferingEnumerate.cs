using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{

	public class XRLOfferingEnumerateResp : XRLPayload
	{
		public short	RecordSize;
		public short	RecordIndex;
		public ulong	OfferingId;
		public int		OfferingType;
		public int		BitFlags;
		public int		PackageSize;
		public int		InstallSize;
		public DateTime ActivationDate;
		public int		Rating;
		public short	OfferingFlags;           
		public int		TitleSpecificDataLen;
		public int		pbTitleSpecificDataOffset;
		public byte[]	TitleSpecificData;

		public bool		Equals(XRLOfferingEnumerateResp other)
		{
			if (RecordSize!=other.RecordSize)
				return false;
			if (RecordIndex!=other.RecordIndex)
				return false;
			if (OfferingId!=other.OfferingId)
				return false;
			if (OfferingType!=other.OfferingType)
				return false;
			if (BitFlags!=other.BitFlags)
				return false;
			if (PackageSize!=other.PackageSize)
				return false;
			if (InstallSize!=other.InstallSize)
				return false;
			if (ActivationDate!=other.ActivationDate)
				return false;
			if (Rating!=other.Rating)
				return false;
			if (OfferingFlags!=other.OfferingFlags)
				return false;
			if (TitleSpecificDataLen!=other.TitleSpecificDataLen)
				return false;
			if (pbTitleSpecificDataOffset!=other.pbTitleSpecificDataOffset)
				return false;
			return true;
		}
	}

	public class XRLOfferingEnumerateRespHead : XRLPayload
	{
		public short    Records;
		public short    Flags;
		public DateTime LastChangedDate;
	}
	

	/// <summary>
	/// 
	/// </summary>
	public class XRLOfferingEnumerate : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong       UserPUID             =0;
		[XRLPayloadFld(IsTitleId=true)]
		public uint			TitleId              =0;
		public uint        ClientBuffer         =0;
		public int         Rating               =0;
		public DateTime    LastChangedDate      =DateTime.Now;
		public uint        OfferingType         =0;
		public uint        BitFilter            =0;
		public int         DescriptionIndex     =0;
		public ushort      StartingIndex         =0;
		public ushort      MaxResults            =0;                     
			
		// Results
		[XRLPayloadFld(Serialize=false)]
		public short		NumRecords			=0;
		[XRLPayloadFld(Serialize=false)]
		public XRLOfferingEnumerateRespHead Head;
		[XRLPayloadFld(Serialize=false)]
		public XRLOfferingEnumerateResp []Resp;

		protected override string GetServiceName()
		{
			return "/xbos/OfferingEnumerate.ashx";
		}
		
		protected override void ReadResponse(MemoryStream respBuff)
		{
			// read the header off the stream
			Head = new XRLOfferingEnumerateRespHead();
			Head.ReadStream( respBuff );
			
			// read all of the offereing enumerated records
			Resp = new XRLOfferingEnumerateResp[Head.Records];
			for (int i=0; i<Head.Records; i++)
			{
				Resp[i] = new XRLOfferingEnumerateResp();
				Resp[i].ReadStream( respBuff );
			}

			// set a helper variable
			NumRecords = Head.Records;
		}

        public override bool Execute()
        {
            return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering));
        }
		
		public XRLOfferingEnumerate()
		{
		}
	}
}

/*

        private const short MORE_RESULTS    = 0x1;
        private const short NO_MORE_RESULTS = 0x0;


        class XOEnumRecord : XRLObject
        {
            public short  cbRecordSize;
            public short  iRecordIndex;
            public ulong  offeringId;
            public int    dwOfferingType;
            public int    dwBitFlags;
            public int    cbPackageSize;
            public int    cbInstallSize;
            public DateTime ftActivationDate;
            public int    dwRating;
            public short  fOfferingFlags;           
            public int    cbTitleSpecificData       = 1;
            public int    pbTitleSpecificDataOffset = RECORD_LEN;
            public byte[] rgbEnumBlob;
            

            public int SizeInBytes()
            {
                return (RECORD_LEN + rgbEnumBlob.Length);
            }
        }
        const int RECORD_LEN            = 50;

        class XOEnumHeader : XRLObject
        {
            public short    cRecords;
            public short    fFlags;
            public DateTime ftLastChangedDate;
        }
        const int HEADER_LEN            = 12;

*/