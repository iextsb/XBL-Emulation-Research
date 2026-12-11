using System;
using System.IO;
using System.Text;
using System.Net;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Arbitration
{
	/// <summary>
	/// Arbitration Register request XRLPayload.
	/// </summary>
	public class XRLRegister : XRLPayload
	{
		sealed public class Flags
		{
			public const ushort IsTournament=0x0001;
			public const ushort TimeExtendable=0x0002;
			public const ushort HostForwardsPackets=0x0004;
			public const ushort TeamMembershipInfoIncluded=0x0008;
			public const ushort SessionIsFreeForAll=0x0010;
			public const ushort PublisherBasedTournament=0x0020;

			public const ushort flagMask=IsTournament|TimeExtendable|HostForwardsPackets|TeamMembershipInfoIncluded|SessionIsFreeForAll|PublisherBasedTournament;
		}

		public ushort protocolVersion=1;
		public ushort flags=0;
		[XRLPayloadFld(IsTitleId=true)]
		public uint titleId=XOn.DASH_TITLE_ID;
		public ulong sessionId=0UL;
		public ulong sessionNonce=0UL;
		public ushort maxSessionSeconds=0;
		[XRLPayloadFld(Serialize=false)]
		public ulong[] userPuid = new ulong[4] {0UL,0UL,0UL,0UL};
		[XRLPayloadFld(Serialize=false)]
		public uint[] userFlag = new uint[4] {0,0,0,0};
		[XRLPayloadFld(Serialize=false)]
		public float[] userTrust = new float[4] {0.0f,0.0f,0.0f,0.0f,};
		[XRLPayloadFld(Serialize=false)]
		public ulong machinePuid=defaultMPuid;
		[XRLPayloadFld(Serialize=false)]
		public static bool fFrontDoor=true;

		public const float DEFAULT_USER_TRUST = 0.0f;
		public const uint DEFAULT_USER_FLAGS = 0x00000000;
		public const ushort DEFAULT_SESSION_SECONDS = 120;

		public XRLRegister()
		{
			ServiceId=XOService.Arbitration;
		}

        public byte[] ToByteArray()
        {
            System.IO.MemoryStream s = new MemoryStream();
            this.WriteStream(s);
            byte[] dest = new byte[s.Length];
            int pos = 0;
            int b;
            while ((b = s.ReadByte()) != -1)
            {
                dest[pos++] = (byte)b;
            }
            return(dest);
        }

		public XRLRegister DeepClone()
		{
			// Start with a shallow clone
			XRLRegister clone = (XRLRegister)this.MemberwiseClone();
			// Clone XRLPayload objects
			XRLPayload clonePayload = (XRLPayload)clone;
			base.DeepCloneTo(ref clonePayload);
			// Clone XRLRegister objects
			clone.userPuid = (ulong[])this.userPuid.Clone();
			clone.userFlag = (uint[])this.userFlag.Clone();
			clone.userTrust = (float[])this.userTrust.Clone();
			return(clone);
		}

		public override bool Execute()
		{
			//return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xarb));
			//TimeBomb bomb = new TimeBomb(1000);
			//bomb.Start();
			bool retval = Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xarb));
			//bomb.Stop();
			return retval;
		}

		public XRLRegister(ArbitrationSession session, ulong aUserPuid, uint titleId, uint flags)
		{
			ServiceId = XOService.Arbitration;
			userPuid[0] = aUserPuid;
			userTrust[0] = DEFAULT_USER_TRUST;
			userFlag[0] = DEFAULT_USER_FLAGS;
			maxSessionSeconds = DEFAULT_SESSION_SECONDS;
			_SetSession(session);
		}

		public XRLRegister(ArbitrationSession session, ulong []userPuids, uint count)
		{
			ServiceId = XOService.Arbitration;
			for(uint i = 0; i < count; ++i) 
			{
				userPuid[i] = userPuids[i];
				userTrust[i] = DEFAULT_USER_TRUST;
				userFlag[i] = DEFAULT_USER_FLAGS;
			}
			maxSessionSeconds = DEFAULT_SESSION_SECONDS;
			_SetSession(session);
		}

		protected void _SetSession(ArbitrationSession session)
		{
			titleId = session.TitleId;
			sessionId = session.SessionId;
			sessionNonce = session.SessionNonce;
			flags = session.Flags;
		}

		public override byte[] GenerateHttpHeader(IPEndPoint endPoint, MemoryStream reqStream)
		{
			//Early out for front door communication
			if (fFrontDoor) return base.GenerateHttpHeader(endPoint,reqStream);

			//Get the base header and strip off the terminator
			System.Text.ASCIIEncoding AE=new System.Text.ASCIIEncoding();
			string sURL = AE.GetString(base.GenerateHttpHeader(endPoint,reqStream));
			StringBuilder sbURL = new StringBuilder(sURL);
			if (sbURL.Length>=2)
			{
				sbURL.Remove(sbURL.Length-2,2);  //strip last /r/n off
			}

			//Conversions
			ulong requestId = (ulong)new Random().NextDouble() * 0xffffffffffffffff;
			byte [] addr = endPoint.Address.GetAddressBytes();
			uint ip=0;
			for(int i = 0; i < addr.Length; i++) ip = (ip << 8) + addr[i];
			XUIDAndTrust[] xuids = new XUIDAndTrust[userPuid.Length];
			for(int i=0;i<userPuid.Length;i++)
				xuids[i]=new XUIDAndTrust(userPuid[i],userFlag[i],userTrust[i]);

			//Attach HTTP AUTH DATA to headers
			HTTPAuthData authData = new HTTPAuthData((ushort) endPoint.Port,ip,requestId,machinePuid,xuids,this.titleId,(uint)XOService.Arbitration,0);
			sbURL.Append(HTTPAuthData.HTTP_HEADER_AUTH_DATA+":"+authData.GetBase64EncodedString()+"\r\n");
			sbURL.Append("\r\n");
			byte[] Header=AE.GetBytes(sbURL.ToString());
			return Header;
		}

		protected override void SetServices()
		{
			base.SetServices ();
			Slot.AddService(XOService.Arbitration);
		}

		protected override string GetServiceName()
		{
			if (fFrontDoor)
				return @"/xarb/Register.ashx";
			return @"/xarbINH/Register.ashx";
		}

		[XRLPayloadFld(Serialize=false)]
		public XRLRegisterResponse Response=null;

		protected override void ReadResponse(System.IO.MemoryStream responseStream)
		{
			Response=new XRLRegisterResponse();
			Response.ReadStream(responseStream);
		}

		public override void PopulateSlot(ref CSGInfo slot)
		{
			//Early out for In-House communication
			if (!fFrontDoor) return;

			//base.PopulateSlot(ref slot);
			this.SetServices();
			// By default, let's say the user exists.  Tests can override this variable if necessary.
			Slot.UserExists = 1;
			slot.titleId = titleId;

			//Arbitration server pulls machine puid, user puid, user flags, and user trust from auth request
			slot.machinePuid=machinePuid;
			slot.userPuid0=userPuid[0];
			slot.userFlag0=userFlag[0];
			slot.userTrust0=userTrust[0];
			slot.userPuid1=userPuid[1];
			slot.userFlag1=userFlag[1];
			slot.userTrust1=userTrust[1];
			slot.userPuid2=userPuid[2];
			slot.userFlag2=userFlag[2];
			slot.userTrust2=userTrust[2];
			slot.userPuid3=userPuid[3];
			slot.userFlag3=userFlag[3];
			slot.userTrust3=userTrust[3];

			this.ManualSlotSetup = true;
		}
	}

	/// <summary>
	/// Arbitration Register response wiredata
	/// </summary>
	public class XRLRegisterResponse : WireData
	{
		public ushort registeredXboxLen=0;
		public RegisteredXbox[] registeredXbox=null;

		public override WireData ReadStream(BinaryReader binaryReader)
		{
			registeredXboxLen = binaryReader.ReadUInt16();
			registeredXbox = new RegisteredXbox[registeredXboxLen];
			for (int i = 0; i < registeredXboxLen; i++)
			{
				registeredXbox[i] = new RegisteredXbox();
				registeredXbox[i].ReadStream(binaryReader);
			}
			return(this);
		}
	}

	/// <summary>
	/// Arbitration Register response RegisteredXbox wiredata 
	/// </summary>
	public class RegisteredXbox : WireData
	{
		public ulong puid=0UL;
		public byte trustworthyness=0;
		public byte registeredUserLen=0;
		public RegisteredUser[] registeredUser=null;

		public override WireData ReadStream(BinaryReader binaryReader)
		{
			puid = binaryReader.ReadUInt64();
			trustworthyness = binaryReader.ReadByte();
			registeredUserLen = binaryReader.ReadByte();
			registeredUser = new RegisteredUser[registeredUserLen];
			for (int i = 0; i < registeredUserLen; i++)
			{
				registeredUser[i] = new RegisteredUser();
				registeredUser[i].ReadStream(binaryReader);
			}
			return(this);
		}
	}

	/// <summary>
	/// Arbitration Register repsonse RegisteredUser wiredata 
	/// </summary>
	public class RegisteredUser : WireData
	{
		//XUID
		public ulong userId=0UL;
		public uint flags=0;

		public override WireData ReadStream(BinaryReader binaryReader)
		{
			userId = binaryReader.ReadUInt64();
			flags = binaryReader.ReadUInt32();
			return(this);
		}
	}

}
