using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.LiveService.FakeSG;

// Use consts from the real XOn class
using XOnDev = xonline.common.service.XOn;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Billing
{
	public class XeGetRevocationListRequest : XRLPayload
	{
		[XRLPayloadFld(Serialize = false)]
		public uint titleId=XOn.DASH_TITLE_ID;
		[XRLPayloadFld(Serialize = false)]
		public ulong machinePuid=defaultMPuid;
		[XRLPayloadFld(Serialize = false)]
		public IPEndPoint AlternateSigDestination = null;
		[XRLPayloadFld(Serialize=false)]
		public XeGetRevocationListReply Response=null;

		[WireInfo(ArraySize = (int)XOnDev.REVOCATION_LIST_CLIENT_NONCE_SIZE)]
		public byte[] clientNonce;

		protected override void SetServices()
		{
			//base.SetServices();
			Slot.ClearServices();
			Slot.AddService(XOService.DRM);
		}

		protected override string GetServiceName()
		{
			return @"/xbos/GetRevocationList.ashx";
		}

		public override void PopulateSlot(ref CSGInfo slot)
		{
			//base.PopulateSlot(ref slot);
			SetServices();
			slot.UserExists = 1;
			slot.titleId = titleId;
			slot.machinePuid = machinePuid;
			ManualSlotSetup = true;
		}

		public override bool Execute()
		{
			bool retval = Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_drm));
			return retval;
		}

		protected override void ReadResponse(System.IO.MemoryStream responseStream)
		{
			Response = new XeGetRevocationListReply();
			Response.ReadStream(responseStream);
		}
	}

	public class XeGetRevocationListReply : WireData
	{
		[WireInfo(ArraySize = (int)XOnDev.REVOCATION_LIST_SIGNATURE_SIZE)]
		public byte[] signature;

		[WireInfo(ArraySize = (int)XOnDev.REVOCATION_LIST_SERVER_NONCE_SIZE)]
		public byte[] serverNonce;

		public uint _numListEntries = 0;
		public uint numListEntries
		{
			get
			{
				return(_numListEntries);
			}

			set
			{
				if (value > XOnDev.REVOCATION_LIST_MAX_ENTRIES)
				{
					throw new Exception("Broken");
				}
				_numListEntries = value;
			}
		}

		[WireInfo(SizeParam="_numListEntries")]
		public RevocationListEntry[] entries;

		public override WireData ReadStream(BinaryReader binaryReader)
		{
			signature = binaryReader.ReadBytes((int)XOnDev.REVOCATION_LIST_SIGNATURE_SIZE);
			serverNonce = binaryReader.ReadBytes((int)XOnDev.REVOCATION_LIST_SERVER_NONCE_SIZE);
			numListEntries = binaryReader.ReadUInt32();
			entries = new RevocationListEntry[numListEntries];
			for (int i = 0; i < numListEntries; i++)
			{
				entries[i] = new RevocationListEntry();
				entries[i].ReadStream(binaryReader);
			}
			return(this);
		}
	}

	public class RevocationListEntry : WireData
	{
		[WireInfo(ArraySize = (int)XOnDev.REVOCATION_LIST_ENTRY_DIGEST_SIZE)]
		public byte[] digest;

		public override WireData ReadStream(BinaryReader binaryReader)
		{
			digest = binaryReader.ReadBytes((int)XOnDev.REVOCATION_LIST_ENTRY_DIGEST_SIZE);
			return(this);
		}
	}
}