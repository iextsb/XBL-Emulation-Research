using System;
using System.IO;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Stats;


namespace ServerTestFramework.LiveService.Stats
{
	public class XrlSubAttr : WireData
	{
		public XrlTypeInfo Info;
		public XrlAttrData Data;
		private bool _isXenon = false;
		
		public XrlSubAttr()
		{
		}


		public XrlSubAttr(bool isXenon)
		{
			_isXenon=isXenon;
		}

		public XrlSubAttr(ushort id)
		{
			Info = new XrlTypeInfo(id, (byte)XrlAttrType.None);
		}

		public XrlSubAttr(ushort id, uint data)
		{
			Info = new XrlTypeInfo(id, (byte)XrlAttrType.Long);
			Data = new XrlAttrUInt();
			((XrlAttrUInt)Data).Data = data;
		}

		public XrlSubAttr(ushort id, ulong data)
		{
			Info = new XrlTypeInfo(id, (byte)XrlAttrType.LongLong);
			Data = new XrlAttrULong();
			((XrlAttrULong)Data).Data = data;
		}

		public XrlSubAttr(ushort id, double data)
		{
			Info = new XrlTypeInfo(id, (byte)XrlAttrType.Double);
			Data = new XrlAttrDouble();
			((XrlAttrDouble)Data).Data = data;
		}

		public XrlSubAttr(ushort id, string data)
		{
			const ushort Nickname			= 0xFFFD;
			if( id == Nickname)
			{
				Info = new XrlTypeInfo(id, (byte)XrlAttrType.String);
				Data = new XrlAttrString();
				((XrlAttrString)Data).Data = data;
			}
			else
			{
				Info = new XrlTypeInfo(id, (byte)XrlAttrType.String);
				Data = new XrlAttrUTFString();
				((XrlAttrUTFString)Data).Data = data;
				((XrlAttrUTFString)Data).DataLen =(short) data.Length;

			}
		}

		public XrlSubAttr(ushort id, string data,bool IsUTF)
		{			
			if( !IsUTF)
			{
				Info = new XrlTypeInfo(id, (byte)XrlAttrType.String);
				Data = new XrlAttrString();
				((XrlAttrString)Data).Data = data;
			}
			else
			{
				Info = new XrlTypeInfo(id, (byte)XrlAttrType.String);
				Data = new XrlAttrUTFString();
				((XrlAttrUTFString)Data).Data = data;
				((XrlAttrUTFString)Data).DataLen =(short) data.Length;

			}
		}

		override public WireData ReadStream(BinaryReader reader)
		{
			const ushort Nickname			= 0xFFFD;
			Info = (XrlTypeInfo)new XrlTypeInfo().ReadStream(reader);

			if(_isXenon)
			{
				switch (Info.Type)
				{
					case(byte)StatParamTypes.Null:
						Info.Type= (byte)XrlAttrType.None;
						reader.ReadByte();
						break;
					case(byte)StatParamTypes.Int32:
						Info.Type= (byte)XrlAttrType.Long;
						break;
					case(byte)StatParamTypes.Int64:
						Info.Type= (byte)XrlAttrType.LongLong;
						break;
					case(byte)StatParamTypes.Float:
						Info.Type= (byte)XrlAttrType.Double;
						break;
					case(byte)StatParamTypes.Utf8string:
						Info.Type= (byte)XrlAttrType.String;
						break;
				}

			}
			switch (Info.Type)
			{
				case (byte)XrlAttrType.Long:
					Data = (XrlAttrData)new XrlAttrUInt().ReadStream(reader);
					break;
				case (byte)XrlAttrType.LongLong:
					Data = (XrlAttrData)new XrlAttrULong().ReadStream(reader);
					break;
				case (byte)XrlAttrType.Double:
					Data = (XrlAttrData)new XrlAttrDouble().ReadStream(reader);
					break;
				case (byte)XrlAttrType.String:
					if(Info.ID == Nickname)
						Data = (XrlAttrData)new XrlAttrString().ReadStream(reader);
					else
						Data = (XrlAttrData)new XrlAttrUTFString().ReadStream(reader);

					break;
			}

			return this;
		}

		override public void WriteStream(BinaryWriter writer)
		{
			Info.WriteStream(writer);
			if (Data != null)
				Data.WriteStream(writer);
		}

		
		
	}

	public class XrlTypeInfo : WireData
	{
		public ushort ID;
		public byte Type;

		public XrlTypeInfo()
		{
		}

		public XrlTypeInfo(ushort id, byte type)
		{
			ID = id;
			Type = type;
		}
	}

	public enum XrlAttrType
	{
		None = 0,
		Long = 1,
		LongLong = 2,
		Double = 3,
		String = 4,
		Invalid = 5,
	}

	public class XrlAttrData : WireData
	{
	}

	public class XrlAttrUInt : XrlAttrData
	{
		public uint Data;
	}
	
	public class XrlAttrULong : XrlAttrData
	{
		public ulong Data;
	}

	public class XrlAttrDouble : XrlAttrData
	{
		public double Data;
	}

	public class XrlAttrString : XrlAttrData
	{
		public byte DataLen;
		public string Data;
	}

	public class XrlAttrUTFString : XrlAttrData
	{
		public short DataLen;
		public string Data;
	}
}
