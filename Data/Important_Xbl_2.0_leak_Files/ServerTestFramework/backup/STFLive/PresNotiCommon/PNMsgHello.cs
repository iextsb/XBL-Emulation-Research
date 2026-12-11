// PNMsgHello.cs
//
//	Presence or Notification Hello Message
//

using System;
using ServerTestFramework;

namespace ServerTestFramework.LiveService.PresNotiCommon
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Must be the first message sent between servers after establishing a TCP connection.
	/// Format is the same for both Presence and Notification
	/// </summary>
	public class PNMsgHello : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		public PNMsgHello() 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.None;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.None;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_HELLO;
			Msg.Hdr.SeqNum  = PresSeqNum;
			Msg.Hdr.MsgLen = 0;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = 0;
			Msg.Hdr.Sgaddr.SpiSg  = 0;
			Msg.Hdr.Sgaddr.XboxID = 0;

			PNHelloMsgData data = new PNHelloMsgData();
			data.ProtocolVersion = XonPresNoti.CURRENT_XPPROTOCOL_VER;
			data.Description     = "V1.0";
			Msg.Data = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Hello request
	/// </summary>
	public class PNHelloMsgData : PNMsgData
	{
		public uint   ProtocolVersion;  // const: CURRENT_XPPROTOCOL_VER
		[WireInfo(NullTerminated=true, WriteOnlyVarLenString=true)] 
		public string Description;
	}
}