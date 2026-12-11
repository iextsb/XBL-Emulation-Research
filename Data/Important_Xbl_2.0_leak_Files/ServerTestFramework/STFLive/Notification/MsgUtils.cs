// MsgUtils.cs
//
//	Utiliy classes and functions used by messaging that dont' have a better place to be
//

using System;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message notification flags in lower 24 bits and message type in upperbyte
	/// </summary>
	public class MsgNotification : WireData
	{
		MsgNotification( uint dw ) { dwTypeAndFlags = dw; }

		public uint dwTypeAndFlags;

		public byte type  {get{ return (byte)( dwTypeAndFlags >> 24 ); }}
		public uint flags {get{ return  dwTypeAndFlags & 0x00FFFFFF;   }}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Utility functions taken from macros found in xonlinep.h
	/// </summary>
	public class MsgUtility
	{
		public static bool IsMessageTransient( uint msgId )
		{
			return 0 != (msgId & XonPresNoti.MSG_ID_TRANSIENT_MESSAGE );
		}

		public static bool IsNotifyMsgType( byte type ) 
		{
			return (type == XonPresNoti.MSG_TYPE_GAME_INVITE);
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Custom Exception class to carry and identify failures due to invalid message properties 
	/// </summary>
	public class InvalidMsgPropertyException : Exception
	{
		public MsgProperty Prop; 
		public InvalidMsgPropertyException( MsgProperty prop ) : base() { Prop = prop; }
		public InvalidMsgPropertyException( MsgProperty prop, string message) : base(message) { Prop = prop; }
		public InvalidMsgPropertyException( MsgProperty prop, string message, Exception inner) : base(message, inner) { Prop = prop; }
	}
}
