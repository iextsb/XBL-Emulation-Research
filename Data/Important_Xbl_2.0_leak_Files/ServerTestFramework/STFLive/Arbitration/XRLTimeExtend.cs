using System;
using System.IO;
using System.Text;
using System.Net;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Arbitration
{
	/// <summary>
	/// Arbitration TimeExtend request XRLPayload.
	/// </summary>
	public class XRLTimeExtend : XRLPayload
	{
		sealed public class Flags
		{
			public const ushort flagMask=0;
		}

		public ushort protocolVersion=1;
		public ushort flags=0;
		[XRLPayloadFld(IsTitleId=true)]
		public uint titleId=XOn.DASH_TITLE_ID;
		public ulong sessionId=0UL;
		public ulong sessionNonce=0UL;
		public ushort maxSessionSecondsFromNow=0;

		[XRLPayloadFld(Serialize=false)]
		public ulong machinePuid=defaultMPuid;
		[XRLPayloadFld(Serialize=false)]
		public int ReceiveTimeOut = 35000;
		[XRLPayloadFld(Serialize=false)]
		public static bool fFrontDoor=true;

		public XRLTimeExtend()
		{
			ServiceId=XOService.Arbitration;
			transport=FDTransaction.Transports.UDP;
		}

		public XRLTimeExtend DeepClone()
		{
			// Start with a shallow clone
			XRLTimeExtend clone = (XRLTimeExtend)this.MemberwiseClone();
			// Clone XRLPayload objects
			XRLPayload clonePayload = (XRLPayload)clone;
			base.DeepCloneTo(ref clonePayload);
			return(clone);
		}

		protected override void SetServices()
		{
			base.SetServices();
			Slot.AddService(XOService.Arbitration);
		}

		protected override string GetServiceName()
		{
			if (fFrontDoor)
				return @"/xarb/TimeExtend.ashx";
			return @"/xarbINH/TimeExtend.ashx";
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

			//Attach HTTP AUTH DATA to headers
			HTTPAuthData authData = new HTTPAuthData((ushort) endPoint.Port,ip,requestId,0,this.titleId,(uint)XOService.Arbitration,0);
			authData.qwXboxID=this.machinePuid;
			sbURL.Append(HTTPAuthData.HTTP_HEADER_AUTH_DATA+":"+authData.GetBase64EncodedString()+"\r\n");

			//UDP?
			if (transport==FDTransaction.Transports.UDP)
			{
				sbURL.Append("AdaptedFromUDP: Yes\r\n");
			}

			sbURL.Append("\r\n");
			byte[] Header=AE.GetBytes(sbURL.ToString());
			return Header;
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

			//Arbitration server pulls machine puid from auth request
			slot.machinePuid=machinePuid;

			this.ManualSlotSetup = true;
		}

		public override bool Execute()
		{
			//return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xarb));
			//ServerTestFramework.Utilities.TimeBomb bomb = new ServerTestFramework.Utilities.TimeBomb(1000);
			//bomb.Start();

			bool retval = Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xarb));
			//bomb.Stop();
			return retval;
		}

		public override bool Execute(IPEndPoint endPoint)
		{
			if (fFrontDoor==false)
			{
				xAct.transport=FDTransaction.Transports.TCP;
			}
			else
			{
				switch (transport)
				{
					case FDTransaction.Transports.TCP:
						xAct.transport=FDTransaction.Transports.TCP;
						break;
					case FDTransaction.Transports.UDP:
						xAct.transport=FDTransaction.Transports.UDP;
						xAct.ReceiveTimeOut=ReceiveTimeOut;
						xAct.IgnoreUDPReceive=IgnoreUDPReceive;
						break;
				}
			}
			return base.Execute(endPoint);
		}
	}
}
