/*==========================================================================
 *
 *  ArbitrationProt.cs -- This module defines the wire protocol for Arbitration service apis
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

using System;
using System.IO;
using xonline.common.service;


namespace xonline.common.protocol 
{
    public enum ArbitrationSessionOutcome { Undetermined, Successful, Minority, Failed, Problematic }

    public class ArbitrationXUIDAndTrust : WireData
    {
        [WireInfo(HexString=true)]
        public ulong qwUserID;
        [WireInfo(HexString=true)]
        public uint dwUserFlags;
        public float userTrust;
    }
    
    public class ArbitrationBundle : WireData
    {
        public int index;
        public uint count;
        public double totalTrust;
    }
    
    public class ArbitrationXboxInfo : WireData
    {
        public byte timeExtendCount;
        public byte reportCount;
        [WireInfo(HexString=true)]
        public ushort reportFlags;
        [WireInfo(HexString=true)]
        public ulong xboxID;
        public int userCount;
        [WireInfo(SizeParam="userCount")]        
        public ArbitrationXUIDAndTrust[] users;
        public double trust;
        public byte normalizedTrust;
        public int bundleIndex;
        public int diconnectedXboxCount;
        [WireInfo(SizeParam="diconnectedXboxCount", HexString=true)]        
        public ulong[] diconnectedXboxes;
    }

    public class ArbitrationSuspiciousInfo : WireData
    {
        public int type; // 1, 2, or 3
        public int messageLen;
        public string message;
        public int xboxCount;
        [WireInfo(SizeParam="xboxCount", HexString=true)]        
        public ulong[] xboxes;
        public int userCount;
        [WireInfo(SizeParam="userCount", HexString=true)]        
        public ulong[] users;
    }

    public class ArbitrationTitleParameters : WireData
    {
        public double BaseTrust; // Base trust rewarded per Xbox
        public double MinorityQuorum;
        public double UserTournamentAmplification;
        public double PublisherTournamentAmplification;
        public uint BaseSessionTime;
        public double FermiK; // Constant in Fermi function
    }

    //
    // Request for DebugResult
    //
    public class ArbitrationDebugResultRequest : XRLObject2
    {
        public ushort version;
        [WireInfo(HexString=true)]
        public ushort flags;
        [WireInfo(HexString=true)]
        public uint titleID;
        [WireInfo(HexString=true)]
        public ulong sessionID;
        [WireInfo(HexString=true)]
        public ulong sessionNonce;

        public byte[] sessionKey
        {
            get
            {
                MemoryStream titleIDSessionIDAndNonceMemStream = new MemoryStream(20);
                BinaryWriter writer = new BinaryWriter(titleIDSessionIDAndNonceMemStream);
                writer.Write(titleID);
                writer.Write(sessionID);
                writer.Write(sessionNonce);
                return (byte[])titleIDSessionIDAndNonceMemStream.ToArray();
            }
        }
    }
    
    //
    // Response from DebugResult request
    //
    public class ArbitrationDebugResultResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public uint titleID;
        [WireInfo(HexString=true)]
        public ulong sessionID;
        [WireInfo(HexString=true)]
        public ulong sessionNonce;
        public ArbitrationTitleParameters titleParameters;
        [WireInfo(HexString=true)]
        public ushort flags;
        public ushort maxSessionSeconds;
        public ushort secondsLeftTillTimeout;
        public DateTime startTime;
        public double sessionSeconds;
        
        public int xboxCount;
        [WireInfo(SizeParam="xboxCount")]        
        public ArbitrationXboxInfo[] xboxes;

        public int teamTicketCount;
        
        public double totalTrust;
        public uint reportCount;
        public bool arbitrated;
        
        public int result; // ArbitrationSessionOutcome
        public int nonProblematicResult; // ArbitrationSessionOutcome
        public float trustModificationScale;

        public int bundleCount;
        [WireInfo(SizeParam="bundleCount")]        
        public ArbitrationBundle[] bundles;
        public int submittedBundleIndex;
        
        public int suspiciousInfoCount;
        [WireInfo(SizeParam="suspiciousInfoCount")]        
        public ArbitrationSuspiciousInfo[] suspiciousInfo;
    }
    
    
    // 
    // Request for ReportResult
    //
    public class ArbitrationReportResultRequest : XRLObject2
	{
		public class Flags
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
		public uint titleId=XOn.DASH_TITLE_ID;
		public ulong sessionId=0UL;
		public ulong sessionNonce=0UL;
		public LostConnectivityInfo lostConnectivityInfo=null;
		public SuspiciousInfo type1SuspiciousInfo= null;
		public SuspiciousInfo type2SuspiciousInfo= null;
		public SuspiciousInfo type3SuspiciousInfo= null;
		public StatsBundle statsBundle= null;
		public TournamentBundle tournamentBundle=null;
        

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(protocolVersion);
            binaryWriter.Write(flags);
            binaryWriter.Write(titleId);
            binaryWriter.Write(sessionId);
            binaryWriter.Write(sessionNonce);
            if (lostConnectivityInfo != null) lostConnectivityInfo.WriteStream(binaryWriter);
    		if (type1SuspiciousInfo != null) type1SuspiciousInfo.WriteStream(binaryWriter);
    		if (type2SuspiciousInfo!= null) type2SuspiciousInfo.WriteStream(binaryWriter);
    		if (type3SuspiciousInfo!= null) type3SuspiciousInfo.WriteStream(binaryWriter);
    		if (statsBundle!= null) statsBundle.WriteStream(binaryWriter);
    		if (tournamentBundle!= null) tournamentBundle.WriteStream(binaryWriter);;
            
        }
            
        

    }
    
	/// <summary>
	/// Arbitration ReportResult request LostConnectivityInfo wiredata
	/// </summary>
	public class LostConnectivityInfo : WireData
	{
		public byte xboxPuidLen=0;
		public ulong[] xboxPuid=null;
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
	}

	/// <summary>
	/// Arbitration ReportResult request StatsBundle wiredata
	/// </summary>
	public class StatsBundle : WireData
	{
		public uint bundleLen=0;
		public byte[] bundle=null;
	}

	/// <summary>
	/// Arbitration ReportResult request TournamentBundle wiredata
	/// </summary>
	public class TournamentBundle : WireData
	{
		public uint bundleLen=0;
		public byte[] bundle=null;
	}
    
}



