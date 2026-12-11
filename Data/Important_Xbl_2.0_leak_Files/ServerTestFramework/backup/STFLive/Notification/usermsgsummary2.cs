// UserMsgSummary.cs
//
//	Message summary protocol data 
//

using System;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message summary data
	/// </summary>
	public class UserMsgSummary2 : WireData
	{
		public ulong   SenderID;
		public ulong   SenderContext;
		public MsgTime SentTime;
		public uint    MessageID;
		public uint    MessageFlags;
		public uint    SenderTitleID;
		public ushort  ExpireMinutes; // An offset in minutes from the sent time
		public ushort  cbDetails;
		public byte    MessageType;
		[WireInfo(ArraySize=15)] // XONLINE_GAMERTAG_SIZE-1      
		public string  SenderName;
		[WireInfo(UnicodeEncoded=true,NullTerminated=false,ArraySize=40)] // XONLINE_MAX_SUBJECT_SIZE * 2 bytes
		public string  Subject;
	}
}
