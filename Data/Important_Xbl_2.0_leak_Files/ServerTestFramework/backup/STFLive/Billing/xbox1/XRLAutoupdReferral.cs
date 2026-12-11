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
	public class XRLAutoUpdateReferral : XRLPayload
	{
		[XRLPayloadFld(IsMPuid=true)]
		public ulong      MachineId            =0;    
		[XRLPayloadFld(IsTitleId=true)]
		public uint       TitleId              =0;    
        [XRLPayloadFld(IsTitleVersion=true)]
		public uint		dwBaseVersion		= 0;// Base version (Dash only)
			
		[XRLPayloadFld(Serialize=false)]
		public XRLAutoUpdateReferralHead Head;
		[XRLPayloadFld(Serialize=false)]
		public XRLAutoUpdateReferralLocation []Locs;

		protected override string GetServiceName()
		{
			return "/xbos/AutoupdReferral.ashx";
		}

		protected override void ReadResponse(MemoryStream respBuff)
		{
			Head = new XRLAutoUpdateReferralHead();
			Head.ReadStream( respBuff );

			Locs = new XRLAutoUpdateReferralLocation[Head.Locations];
			for (int i = 0; i < Head.Locations; i++)
			{
				Locs[i]=new XRLAutoUpdateReferralLocation();
				Locs[i].ReadStream( respBuff );
			}
		}

		public override bool Execute()
		{
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_autoupdate));
		}
	}


	public class XRLAutoUpdateReferralLocation : XRLPayload
	{
		public ushort Rank;             // Rank
		public ushort XrlLen;			// Length of XRL
		public string Xrl;            // XRL to update package
	}

	public class XRLAutoUpdateReferralHead : XRLPayload
	{
		public ushort Flags;			// Flags
		public ushort Locations;		// Number of XRLs 
		public uint   PackageSize;		// Wire size of package
		public uint   InstallSize;		// Accurate install size
		public uint   TitleVersion;		// Update version
		[WireInfo(ArraySize=16)]          
		public byte[] SymKey;           // Symmetric key
		[WireInfo(ArraySize=284)]          
		public byte[] PubKey;           // Public key

		// Followed by cLocations of packed XoAutoupdReferralLocation records
	}
}
