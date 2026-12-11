using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Billing
{
	/// <summary>
	/// Summary description for XRLOfferingDetails.
	/// </summary>
	public class XRLContentReferral : XRLPayload
	{
		[XRLPayloadFld(IsMPuid=true)]
		public ulong		MachineId				=0;
		[XRLPayloadFld(IsUPuid=true)]
		public ulong		UserPuid0				=0;
		public ulong		UserPuid1				=0;
		public ulong		UserPuid2				=0;
		public ulong		UserPuid3				=0;
		[XRLPayloadFld(IsTitleId=true)]
		public uint			TitleId					=0;
		public ulong		OfferingId				=0;
		public uint			Rating					=0;

		[XRLPayloadFld(Serialize=false)]
		public XRLContentReferralHead Head;

		[XRLPayloadFld(Serialize=false)]
		public XRLContentReferralLocation []Locs;

		public XRLContentReferral()
		{
			this.ServiceId = XOService.Billing_Offering;
		}

		protected override string GetServiceName()
		{
			return "/xbos/ContentReferral.ashx";
		}

		protected override void ReadResponse(MemoryStream respBuff)
		{
			Head = new XRLContentReferralHead();
			Head.ReadStream( respBuff );

			Locs = new XRLContentReferralLocation[Head.Locations];

			for (int i=0; i < Head.Locations; i++)
			{
				Locs[i] = new XRLContentReferralLocation();
				Locs[i].ReadStream( respBuff );
			}
		}

		public override bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering));
		}

	}


	public class XRLContentReferralLocation : XRLPayload
	{
		public ushort Rank;             // Rank
		public ushort XrlLen;			// Length of XRL
		public string Xrl;            // XRL to update package
	}

	public class XRLContentReferralHead : XRLPayload
	{
		public ushort Flags;			// Flags
		public ushort Locations;		// Number of XRLs
		public uint   PackageSize;		// Wire size of package
		public uint   InstallSize;		// Accurate install size
		public uint   BitFlags;			// Update version
		[WireInfo(ArraySize=16)]
		public byte[] SymKey;           // Symmetric key
		[WireInfo(ArraySize=284)]
		public byte[] PubKey;           // Public key

		// Followed by cLocations of packed XoAutoupdReferralLocation records
	}
}
