using System;
using System.IO;
using System.Text;
using System.Net;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Arbitration
{
	/// <summary>
	/// Arbitration ReportResult request XRLPayload.
	/// </summary>
	public class XRLReportResult : XRLPayload
	{
		sealed public class Flags
		{
			public const ushort VoluntarilyQuit=0x8000;
			public const ushort SessionHost=0x4000;
			public const ushort LostConnectivity=0x2000;
			public const ushort LostConnectivityInfoSubmit=0x1000;
			public const ushort SuspiciousInfo1Submit=0x0800;
			public const ushort SuspiciousInfo2Submit=0x0400;
			public const ushort SuspiciousInfo3Submit=0x0200;
			public const ushort StatsBundleInfoSubmit=0x0100;
			public const ushort TournamentBundleInfoSubmit=0x0080;

			public const ushort flagMask=VoluntarilyQuit|SessionHost|LostConnectivity|LostConnectivityInfoSubmit|SuspiciousInfo1Submit|SuspiciousInfo2Submit|SuspiciousInfo3Submit|StatsBundleInfoSubmit|TournamentBundleInfoSubmit;

		}

		public ushort protocolVersion=1;
		public ushort flags=0;
		[XRLPayloadFld(IsTitleId=true)]
		public uint titleId=XOn.DASH_TITLE_ID;
		public ulong sessionId=0UL;
		public ulong sessionNonce=0UL;
		public LostConnectivityInfo lostConnectivityInfo=null;
		public SuspiciousInfo type1SuspiciousInfo=null;
		public SuspiciousInfo type2SuspiciousInfo=null;
		public SuspiciousInfo type3SuspiciousInfo=null;
		public StatsBundle statsBundle=null;
		public TournamentBundle tournamentBundle=null;

		[XRLPayloadFld(Serialize=false)]
		public ulong machinePuid=defaultMPuid;
		[XRLPayloadFld(Serialize=false)]
		public IPEndPoint AlternateStatsDestination=null;
		[XRLPayloadFld(Serialize=false)]
		public IPEndPoint AlternateQueryDestination=null;

		[XRLPayloadFld(Serialize=false)]
		public int UdpReceiveTimeOut = 35000;
		[XRLPayloadFld(Serialize=false)]
		public static bool fFrontDoor=true;

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(protocolVersion);
			binaryWriter.Write(flags);
			binaryWriter.Write(titleId);
			binaryWriter.Write(sessionId);
			binaryWriter.Write(sessionNonce);
			if (lostConnectivityInfo != null)
			{
				lostConnectivityInfo.WriteStream(binaryWriter);
			}
			if (type1SuspiciousInfo != null)
			{
				type1SuspiciousInfo.WriteStream(binaryWriter);
			}
			if (type2SuspiciousInfo != null)
			{
				type2SuspiciousInfo.WriteStream(binaryWriter);
			}
			if (type3SuspiciousInfo != null)
			{
				type3SuspiciousInfo.WriteStream(binaryWriter);
			}
			if (statsBundle != null)
			{
				statsBundle.WriteStream(binaryWriter);
			}
			if (tournamentBundle != null)
			{
				tournamentBundle.WriteStream(binaryWriter);
			}
		}

		public XRLReportResult()
		{
			ServiceId=XOService.Arbitration;
			transport=FDTransaction.Transports.TCP;	
		}

		public XRLReportResult DeepClone()
		{
			// Start with a shallow clone
			XRLReportResult clone = (XRLReportResult)this.MemberwiseClone();
			// Clone XRLPayload objects
			XRLPayload clonePayload = (XRLPayload)clone;
			base.DeepCloneTo(ref clonePayload);
			// Clone XRLReportResult objects
			if (this.lostConnectivityInfo != null)
			{
				clone.lostConnectivityInfo = this.lostConnectivityInfo.DeepClone();
			}
			if (this.type1SuspiciousInfo != null)
			{
				clone.type1SuspiciousInfo = this.type1SuspiciousInfo.DeepClone();
			}
			if (this.type2SuspiciousInfo != null)
			{
				clone.type2SuspiciousInfo = this.type2SuspiciousInfo.DeepClone();
			}
			if (this.type3SuspiciousInfo != null)
			{
				clone.type3SuspiciousInfo = this.type3SuspiciousInfo.DeepClone();
			}
			if (this.statsBundle != null)
			{
				clone.statsBundle = this.statsBundle.DeepClone();
			}
			if (this.tournamentBundle != null)
			{
				clone.tournamentBundle = this.tournamentBundle.DeepClone();
			}
			if (this.AlternateStatsDestination != null)
			{
				clone.AlternateStatsDestination = (IPEndPoint)this.AlternateStatsDestination.Create(this.AlternateStatsDestination.Serialize());
			}
			if (this.AlternateQueryDestination != null)
			{
				clone.AlternateQueryDestination = (IPEndPoint)this.AlternateQueryDestination.Create(this.AlternateQueryDestination.Serialize());
			}
			return(clone);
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
						xAct.ReceiveTimeOut=UdpReceiveTimeOut;
						xAct.IgnoreUDPReceive=IgnoreUDPReceive;
						break;
				}
			}
			return base.Execute(endPoint);
		}

		protected override void SetServices()
		{
			base.SetServices ();
			Slot.AddService(XOService.Arbitration);
		}

		protected override string GetServiceName()
		{
			if (fFrontDoor)
				return @"/xarb/ReportResult.ashx";
			return @"/xarbINH/ReportResult.ashx";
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

		public override byte[] GenerateHttpHeader(IPEndPoint endPoint, MemoryStream reqStream)
		{
			if ((AlternateStatsDestination == null) && (AlternateQueryDestination == null) && (fFrontDoor))
			{
				return base.GenerateHttpHeader(endPoint,reqStream);
			}

			System.Text.ASCIIEncoding AE=new System.Text.ASCIIEncoding();
			string sURL = AE.GetString(base.GenerateHttpHeader(endPoint,reqStream));
			StringBuilder sbURL = new StringBuilder(sURL);
			if (sbURL.Length>=2)
			{
				sbURL.Remove(sbURL.Length-2,2);  //strip last /r/n off
			}
			if ((AlternateStatsDestination != null) && (this.statsBundle != null) && (this.statsBundle.bundle != null))
			{
				sbURL.Append("AlternateStatsDestination: http://"+AlternateStatsDestination.Address.ToString()+
					":"+AlternateStatsDestination.Port.ToString()+
					"/S"+
					this.sessionId.ToString("X16")+ this.sessionNonce.ToString("X16")+this.statsBundle.bundle.GetLength(0).ToString("X8")+
					".ashx\r\n");
/*
				System.Diagnostics.Debug.WriteLine("GenerateHttpHeader: AlternateStatsDestination: http://"+AlternateStatsDestination.Address.ToString()+
					":"+AlternateStatsDestination.Port.ToString()+
					"/S"+
					this.sessionId.ToString("X16")+ this.sessionNonce.ToString("X16")+this.statsBundle.bundle.GetLength(0).ToString("X8")+
					".ashx");
*/
			}
			if ((AlternateQueryDestination != null) && (this.tournamentBundle != null) && (this.tournamentBundle.bundle != null))
			{
				sbURL.Append("AlternateQueryDestination: http://"+AlternateQueryDestination.Address.ToString()+
					":"+AlternateQueryDestination.Port.ToString()+
					"/Q"+
					this.sessionId.ToString("X16")+ this.sessionNonce.ToString("X16")+this.tournamentBundle.bundle.GetLength(0).ToString("X8")+
					".ashx\r\n");
/*
				System.Diagnostics.Debug.WriteLine("GenerateHttpHeader: AlternateQueryDestination: http://"+AlternateQueryDestination.Address.ToString()+
					":"+AlternateQueryDestination.Port.ToString()+
					"/Q"+
					this.sessionId.ToString("X16")+ this.sessionNonce.ToString("X16")+this.tournamentBundle.bundle.GetLength(0).ToString("X8")+
					".ashx");
*/
			}

			if (!fFrontDoor)
			{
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
			}

			sbURL.Append("\r\n");
			byte[] Header=AE.GetBytes(sbURL.ToString());
			return Header;
		}
	}

	/// <summary>
	/// Arbitration ReportResult request LostConnectivityInfo wiredata
	/// </summary>
	public class LostConnectivityInfo : WireData
	{
		public byte xboxPuidLen=0;
		public ulong[] xboxPuid=null;

		public LostConnectivityInfo DeepClone()
		{
			LostConnectivityInfo clone = (LostConnectivityInfo)this.MemberwiseClone();
			if (xboxPuid != null)
			{
				clone.xboxPuid = (ulong[])this.xboxPuid.Clone();
			}
			return(clone);
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			if (xboxPuid != null)
			{
				xboxPuidLen = (byte)xboxPuid.Length;
				binaryWriter.Write(xboxPuidLen);
				foreach (ulong puid in xboxPuid)
				{
					binaryWriter.Write(puid);
				}
			}
			else
			{
				binaryWriter.Write(xboxPuidLen);
			}
		}
	}
	
	/// <summary>
	/// Arbitration ReportResult request SuspiciousInfo wiredata
	/// </summary>
	public class SuspiciousInfo : WireData
	{
		public byte messageLen=0;
		public byte[] message=null;
		public byte relatedXboxLen=0;
		public ulong[] relatedXbox=null;
		public byte relatedUserLen=0;
		public ulong[] relatedUser=null;

		public SuspiciousInfo DeepClone()
		{
			SuspiciousInfo clone = (SuspiciousInfo)this.MemberwiseClone();
			if (message != null)
			{
				clone.message = (byte[])this.message.Clone();
			}
			if (relatedXbox != null)
			{
				clone.relatedXbox = (ulong[])this.relatedXbox.Clone();
			}
			if (relatedUser != null)
			{
				clone.relatedUser = (ulong[])this.relatedUser.Clone();
			}
			return(clone);
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			if (message != null)
			{
				messageLen = (byte)message.Length;
				binaryWriter.Write(messageLen);
				binaryWriter.Write(message);
			}
			else
			{
				binaryWriter.Write(messageLen);
			}

			if (relatedXbox != null)
			{
				relatedXboxLen = (byte)relatedXbox.Length;
				binaryWriter.Write(relatedXboxLen);
				foreach (ulong xbox in relatedXbox)
				{
					binaryWriter.Write(xbox);
				}
			}
			else
			{
				binaryWriter.Write(relatedXboxLen);
			}

			if (relatedUser != null)
			{
				relatedUserLen = (byte)relatedUser.Length;
				binaryWriter.Write(relatedUserLen);
				foreach (ulong user in relatedUser)
				{
					binaryWriter.Write(user);
				}
			}
			else
			{
				binaryWriter.Write(relatedUserLen);
			}
		}
	}

	/// <summary>
	/// Arbitration ReportResult request StatsBundle wiredata
	/// </summary>
	public class StatsBundle : WireData
	{
		public uint bundleLen=0;
		public byte[] bundle=null;

		public StatsBundle DeepClone()
		{
			StatsBundle clone = (StatsBundle)this.MemberwiseClone();
			if (bundle != null)
			{
				clone.bundle = (byte[])this.bundle.Clone();
			}
			return(clone);
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			if (bundle != null)
			{
				bundleLen = (uint)bundle.Length;
				binaryWriter.Write(bundleLen);
				binaryWriter.Write(bundle);
			}
			else
			{
				binaryWriter.Write(bundleLen);
			}
		}
	}

	/// <summary>
	/// Arbitration ReportResult request TournamentBundle wiredata
	/// </summary>
	public class TournamentBundle : WireData
	{
		public uint bundleLen=0;
		public byte[] bundle=null;

		public TournamentBundle DeepClone()
		{
			TournamentBundle clone = (TournamentBundle)this.MemberwiseClone();
			if (bundle != null)
			{
				clone.bundle = (byte[])this.bundle.Clone();
			}
			return(clone);
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			if (bundle != null)
			{
				bundleLen = (uint)bundle.Length;
				binaryWriter.Write(bundleLen);
				binaryWriter.Write(bundle);
			}
			else
			{
				binaryWriter.Write(bundleLen);
			}
		}
	}
}
