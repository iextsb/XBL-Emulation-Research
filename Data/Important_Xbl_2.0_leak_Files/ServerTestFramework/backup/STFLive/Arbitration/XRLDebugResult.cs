using System;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Arbitration
{
	/// <summary>
	/// Arbitration DebugResult request XRLPayload.
	/// </summary>
	public class XRLDebugResult : XRLPayload
	{
		public ushort protocolVersion=1;
		public ushort flags=0;
		[XRLPayloadFld(IsTitleId=true)]
		public uint titleId=XOn.DASH_TITLE_ID;
		public ulong sessionId=0UL;
		public ulong sessionNonce=0UL;
		[XRLPayloadFld(Serialize=false)]
		public static bool fFrontDoor=true;

		public XRLDebugResult()
		{
			ServiceId=XOService.Arbitration;
		}

		public override bool Execute()
		{
			return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xarb));
		}

		protected override void SetServices()
		{
			base.SetServices ();
			Slot.AddService(XOService.Arbitration);
		}

		protected override string GetServiceName()
		{
			if (fFrontDoor)
				return @"/xarb/DebugResult.ashx";
			return @"/xarbINH/DebugResult.ashx";
		}

		[XRLPayloadFld(Serialize=false)]
		public XRLDebugResultResponse Response=null;

		protected override void ReadResponse(System.IO.MemoryStream responseStream)
		{
			Response=new XRLDebugResultResponse();
			Response.ReadStream(responseStream);
		}

	}

	/// <summary>
	/// Arbitration DebugResult response wiredata
	/// </summary>
	public class XRLDebugResultResponse : WireData
	{
		public uint titleId;
		public ulong sessionId;
		public ulong sessionNonce;
		public double baseTrust;
		public double minorityQuorum;
		public double UserTournamentAmplification;
		public double PublisherTournamentAmplification;
		public uint BaseSessionTime;
		public double fermiK;
		public ushort flags;
		public ushort maxSessionSeconds;
		public ushort secondsLeftTillTimeout;
		public DateTime startTime;        
		public double sessionSeconds;
		public int xboxInfoLen;
		public ArbitrationXboxInfo[] xboxInfo;
		public int teamTicketCount;
		public double totalTrust;
		public uint reportCount;
		public bool arbitrated;
		public int result;
		public int nonProblematicResult;
		public float trustModificationScale;
		public int bundleLen;
		public ArbitrationBundle[] bundle;
		public int submittedBundleIndex;        
		public int suspiciousInfoLen;
		public ArbitrationSuspiciousInfo[] suspiciousInfo;
	}

	/// <summary>
	/// Arbitration DebugResult response ArbitrationXboxInfo wiredata
	/// </summary>
	public class ArbitrationXboxInfo : WireData
	{
		public byte timeExtendCount;
		public byte reportCount;
		public ushort reportFlags;
		public ulong xboxID;
		public int userXUIDAndTrustLen;
		public ArbitrationXUIDAndTrust[] userXUIDAndTrust;
		public double trust;
		public byte normalizedTrust;
		public int bundleIndex;
		public int diconnectedXboxLen;
		public ulong[] diconnectedXbox;
	}

	/// <summary>
	/// Arbitration DebugResult response ArbitrationXUIDAndTrust wiredata
	/// </summary>
	public class ArbitrationXUIDAndTrust : WireData
	{
		public ulong qwUserID;
		public uint dwUserFlags;
		public float userTrust;
	}

	/// <summary>
	/// Arbitration DebugResult response ArbitrationBundle wiredata
	/// </summary>
	public class ArbitrationBundle : WireData
	{
		public int index;
		public uint count;
		public double totalTrust;
	}

	/// <summary>
	/// Arbitration DebugResult response ArbitrationSuspiciousInfo wiredata
	/// </summary>
	public class ArbitrationSuspiciousInfo : WireData
	{
		public int type;
		public int messageLen;
		public string message;
		public int xboxLen;
		public ulong[] xbox;
		public int userLen;
		public ulong[] user;
	}
}
