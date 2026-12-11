// SystemMsgSummary.cs
//
//	Message summary protocol data 
//

using System;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// System message summary data
	/// </summary>
	public class SystemMsgSummary : WireData
	{
		public uint     TitleID;
		public ulong    SenderContext;
		public DateTime SentTime;
		public uint     Region;
		public uint     MessageID;
		public uint     MessageFlags;
		public ushort   ExpireMinutes; // An offset in minutes from the sent time
		public ushort   cbDetails;
		public byte     MessageType;
		[WireInfo(ArraySize=15)] // XONLINE_GAMERTAG_SIZE-1      
		public string   SenderName;
		[WireInfo(ArraySize=64)] // XMSG_SYSTEM_MESSAGE_DESCRIPTION_LEN
		public string   Description;
	}
}