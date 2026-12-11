// UserMsgSummary.cs
//
//	Message summary protocol data 
//

using System;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Messaging protocol time is a shortened offset from 1/1/2003
	/// </summary>
	public class MsgTime : WireData
	{
		public uint time;

		// 1/1/2003 - used for conversion between FILETIME and MSGTIME
		public const ulong FT_MSGTIME_BEGIN = 0x01C2B128BA2B4000;

		public DateTime dt
		{
			set{ time = (uint)( ((ulong)(value.ToFileTimeUtc()) - FT_MSGTIME_BEGIN) / 10000000 ); }
			get{ return DateTime.FromFileTimeUtc( (long)( ((ulong)(time) * 10000000) + FT_MSGTIME_BEGIN ) ); }
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message summary data
	/// </summary>
	public class UserMsgSummary : WireData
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
	}
}