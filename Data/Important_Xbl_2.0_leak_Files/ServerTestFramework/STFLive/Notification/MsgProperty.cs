// MsgProperty.cs
//
//	Message property protocol data
//
//
using System;
using System.IO;
using System.Text;

using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
	/// <summary>
	/// Message Property tags occupy a word where the upper byte indicates the property's 
	/// data type, and the lower byte indicates a unique identifier for the property.
	/// Property identifiers only need to be unique within a given message type.
	/// </summary>
	public class MsgPropertyTag : WireData
	{
		public ushort tag;

		public const ushort size = 2;

		public static ushort Make( byte type, byte id ) 
		{ 
			return (ushort)( ((ushort)type << 8) | id ); 
		}
			
		public byte id   {get{ return (byte)( tag & 0xff ); }}
		public byte type {get{ return (byte)( tag >> 8 );   }}
	}

    
	/// <summary>
	/// Message Property contains the tag and a value who's meaning depends on property
	/// type. 
	/// </summary>
	public class MsgProperty : WireData
	{
		// This property's type and unique identifier
		public MsgPropertyTag wPropTag = new MsgPropertyTag();
		
		// Value depends on property type
		public ushort _data;     

		public const ushort size = MsgPropertyTag.size + 2;

        public byte id      { get { return wPropTag.id; } }
        public byte type    { get { return wPropTag.type; } }

        public ushort tag
        {
            get { return wPropTag.tag; }
            set { wPropTag.tag = value; }
        }

        public ushort data 
        {
            get { return _data; }
            set { _data = value; }
        }

		// For type XONLINE_MSG_PROP_TYPE_I2
		public ushort wordData 
		{
			get{ return _data;  }
			set{ _data = value; }
		}
		
		// For type XONLINE_MSG_PROP_TYPE_I1
		public byte byteData 
		{
			get{ return (byte)_data; }
			set{ _data = value;      }
		}

		// For type XONLINE_MSG_PROP_TYPE_BOOL
		public bool boolData 
		{
			get{ return _data == 1;       }
			set{ _data = (ushort)(value ? 1 : 0); }
		}
	
		// For all other types the offset from the start of MsgDeatails property data blob 
		public ushort offset 
		{
			get{ return _data;  }
			set{ _data = value; }
		}

        public static MsgPropertyWrapped NULLProperty()
        {
            return NULLProperty(1 | (XonPresNoti.MSG_PROP_TYPE_NULL << 8));
        }
        public static MsgPropertyWrapped NULLProperty(ushort tag)
        {
            MsgPropertyWrapped prop = new MsgPropertyWrapped(0);
            prop.tag = tag;
            prop.data = 0;
            return prop;
        }

        public static MsgPropertyWrapped I1Property(byte data)
        {
            return I1Property(1 | (XonPresNoti.MSG_PROP_TYPE_I2 << 8), data);
        }
        public static MsgPropertyWrapped I1Property(ushort tag, byte data)
        {
            MsgPropertyWrapped prop = new MsgPropertyWrapped(0);
            prop.tag = tag;
            prop.byteData = data;
            return prop;
        }

        public static MsgPropertyWrapped I2Property(ushort data)
        {
            return I2Property(1 | (XonPresNoti.MSG_PROP_TYPE_I2 << 8), data);
        }
        public static MsgPropertyWrapped I2Property(ushort tag, ushort data)
        {
            MsgPropertyWrapped prop = new MsgPropertyWrapped(0);
            prop.tag = tag;
            prop.wordData = data;
            return prop;
        }

        public static MsgPropertyWrapped I4Property(uint data)
        {
            return I4Property(1 | (XonPresNoti.MSG_PROP_TYPE_I4 << 8), data);
        }
        public static MsgPropertyWrapped I4Property(ushort tag, uint data)
        {
            MsgPropertyWrapped prop = new MsgPropertyWrapped(4);
            prop.tag = tag;
            prop.data = MsgProperty.size;
            prop.GetWriter().Write(data);
            return prop;
        }

        public static MsgPropertyWrapped I8Property(ulong data)
        {
            return I8Property(1 | (XonPresNoti.MSG_PROP_TYPE_I8 << 8), data);
        }
        public static MsgPropertyWrapped I8Property(ushort tag, ulong data)
        {
            MsgPropertyWrapped prop = new MsgPropertyWrapped(8);
            prop.tag = tag;
            prop.data = MsgProperty.size;
            prop.GetWriter().Write(data);
            return prop;
        }

        public static MsgPropertyWrapped StringProperty(string data)
        {
            return StringProperty(1 | (XonPresNoti.MSG_PROP_TYPE_STRING << 8), data);
        }
        public static MsgPropertyWrapped StringProperty(ushort tag, string data)
        {
            MsgPropertyString str = new MsgPropertyString();
            str.sLen = (ushort)data.Length;
            str.s = data;

            MsgPropertyWrapped prop = new MsgPropertyWrapped(str);
            prop.tag = tag;
            prop.data = MsgProperty.size;
            return prop;
        }

        public static MsgPropertyWrapped FileTimeProperty(DateTime data)
        {
            return FileTimeProperty(1 | (XonPresNoti.MSG_PROP_TYPE_FILETIME << 8), data);
        }
        public static MsgPropertyWrapped FileTimeProperty(ushort tag, DateTime data)
        {
            MsgPropertyWrapped prop = new MsgPropertyWrapped(8);
            prop.tag = tag;
            prop.data = MsgProperty.size;
            prop.GetWriter().Write(data.ToFileTime());
            return prop;
        }

        public static MsgPropertyWrapped BinaryProperty(byte [] data)
        {
            return BinaryProperty(1 | (XonPresNoti.MSG_PROP_TYPE_BINARY << 8), data);
        }

        public static MsgPropertyWrapped BinaryProperty(ushort tag, byte[] data)
        {
            MsgPropertyBinary binary = new MsgPropertyBinary();
            binary.dataLen = (ushort)data.Length;
            binary.data = data;
                
            MsgPropertyWrapped prop = new MsgPropertyWrapped(binary);
            prop.tag = tag;
            prop.data = MsgProperty.size;
            return prop;
        }

        public static MsgPropertyWrapped AttachmentProperty(uint cbAttach, uint dwFlags, string url)
        {
            return AttachmentProperty(1 | (XonPresNoti.MSG_PROP_TYPE_ATTACHMENT << 8), cbAttach, dwFlags, url);
        }

        public static MsgPropertyWrapped AttachmentProperty(ushort tag, uint cbAttach, uint dwFlags, string url)
        {
            MsgPropertyAttachment attachment = new MsgPropertyAttachment();
            attachment.cbAttach = cbAttach;
            attachment.dwFlags = dwFlags;
            attachment.urlLen = (uint)url.Length;
            attachment.url = url;

            MsgPropertyWrapped prop = new MsgPropertyWrapped(attachment);
            prop.tag = tag;
            prop.data = MsgProperty.size;
            return prop;
        }

        public static MsgPropertyWrapped BoolProperty(bool data)
        {
            return BoolProperty(1 | (XonPresNoti.MSG_PROP_TYPE_BOOL << 8), data);
        }
        public static MsgPropertyWrapped BoolProperty(ushort tag, bool data)
        {
            MsgPropertyWrapped prop = new MsgPropertyWrapped(0);
            prop.tag = tag;
            prop.boolData = data;
            return prop;
        }
        
        public static MsgPropertyWrapped StringIdProperty(uint data)
        {
            return StringIdProperty(1 | (XonPresNoti.MSG_PROP_TYPE_STRING_ID << 8), data);
        }
        public static MsgPropertyWrapped StringIdProperty(ushort tag, uint data)
        {
            MsgPropertyWrapped prop = new MsgPropertyWrapped(4);
            prop.tag = tag;
            prop.data = MsgProperty.size;
            prop.GetWriter().Write(data);
            return prop;
        }

        /// <summary>
        /// Do a specific read for the type of data stored in this property. If it
        /// exists outside this property than it must preceed this property in the
        /// stream. This is the case for msg properties passed as parameters in
        /// wire protocol. For handling a group of properties in a details blob
        /// use MsgDetails.GetPropertyData() which can handle the stream seek and object
        /// conversion.
        /// </summary>
        public byte[] ReadExtraData(BinaryReader reader)
        {
            byte []exdata = new byte[0];

            switch(wPropTag.type)
			{
				case XonPresNoti.MSG_PROP_TYPE_NULL:
				case XonPresNoti.MSG_PROP_TYPE_BOOL:
				case XonPresNoti.MSG_PROP_TYPE_I1:
				case XonPresNoti.MSG_PROP_TYPE_I2:
                    // Types under 2 bytes are stored directly in the property data
                    break;
				case XonPresNoti.MSG_PROP_TYPE_I4:
				case XonPresNoti.MSG_PROP_TYPE_STRING_ID:
                    exdata = reader.ReadBytes(4);
                    break;
				case XonPresNoti.MSG_PROP_TYPE_FILETIME:
				case XonPresNoti.MSG_PROP_TYPE_I8:
                    exdata = reader.ReadBytes(8);
                    break;
				case XonPresNoti.MSG_PROP_TYPE_STRING:
                    MsgPropertyString propString = new MsgPropertyString();
                    exdata = (byte[])propString.ReadStream(reader);
                    break;
				case XonPresNoti.MSG_PROP_TYPE_BINARY:
					MsgPropertyBinary propBinary = new MsgPropertyBinary();
					exdata = (byte[])propBinary.ReadStream(reader);
                    break;
				case XonPresNoti.MSG_PROP_TYPE_ATTACHMENT:
					MsgPropertyAttachment propAttach = new MsgPropertyAttachment();
					exdata = (byte[])propAttach.ReadStream(reader);
					break;
				default:
					throw new StfException( "Invalid property type:  " + wPropTag.type.ToString("x"));
			}

            return exdata;
        }
	}

    /// <summary>
    ///  Wraps a message property with some extra data to hold
    ///  the actual property data. This can be used for passing
    ///  around properties and using them for parameters to APIs
    ///  such as RevokeMsgEx
    /// </summary>
    public class MsgPropertyWrapped : WireData
    {
        public MsgProperty Property;
        [WireInfo(ArraySize=0)]
        public byte[]      ExtraData;

        public ushort tag {
            get { return Property.tag; }
            set { Property.tag = value; }
        }

        public ushort data {
            get { return Property.data; }
            set { Property.data = value; }
        }

        public byte byteData {
            get { return Property.byteData; }
            set { Property.byteData = value; }
        }

        public ushort wordData {
            get { return Property.wordData; }
            set { Property.wordData = value; }
        }

        public bool boolData {
            get { return Property.boolData; }
            set { Property.boolData = value; }
        }

        public byte type {
            get { return Property.type; }
        }

        /// <summary>
        /// Create the wrapped msg property, allocate cb extra
        /// bytes for the payload.
        /// </summary>
        public MsgPropertyWrapped(uint cb)
        {
            Property  = new MsgProperty();
            ExtraData = new byte[cb];
        }

        /// <summary>
        /// Create the wrapped message property, the extra
        /// wire data will be serialized new into the payload
        /// of this property.
        /// </summary>
        public MsgPropertyWrapped(WireData extraWireData)
        {
            Property = new MsgProperty();

            // Allocate the extra buffer to hold the wiredata
            // and serialize into this buffer
            uint cbytes = (uint)extraWireData.Size();
            ExtraData = new byte[cbytes];
            BinaryWriter writer = new BinaryWriter(new MemoryStream(ExtraData));
            extraWireData.WriteStream(writer);
        }

        public override WireData ReadStream(BinaryReader reader)
        {
            // Read the property object and get extra fixed or variable length
            // data stored after the property.
            Property.ReadStream(reader);
            ExtraData = Property.ReadExtraData(reader);
            return this;
        }

        public override void WriteStream(BinaryWriter writer)
        {
            // Write the property and then the extra data
            // immediately after
            Property.WriteStream(writer);
            writer.Write(ExtraData);
        }

        /// <summary>
        /// Return a writer that allows writing to the allocated
        /// extra block. 
        /// </summary>
        public BinaryWriter GetWriter()
        {
            return new BinaryWriter(new MemoryStream(ExtraData), Encoding.UTF8);
        }
        /// <summary>
        /// Return a reader that allows reading from the
        /// extra block.
        /// </summary>
        public BinaryReader GetReader()
        {
            return new BinaryReader(new MemoryStream(ExtraData));
        }

    }

	/// <summary>
	/// Format of MSG_PROP_TYPE_BINARY property found in MsgDetails property data blob
	/// </summary>
	public class MsgPropertyBinary : WireData
	{
		public ushort dataLen;
		public byte[] data;
	}

	/// <summary>
	/// Format of MSG_PROP_TYPE_ATTACHMENT property found in MsgDetails property data blob
	/// </summary>
	public class MsgPropertyAttachment : WireData
	{
		public uint   cbAttach;
		public uint   dwFlags;
		public uint   urlLen;
		[WireInfo(NullTerminated=true)] 
		public string url;
	}

	/// <summary>
	/// Format of MSG_PROP_TYPE_STRING property found in MsgDetails property data blob
	/// </summary>
	public class MsgPropertyString : WireData
	{
		public ushort sLen;
        [WireInfo(NullTerminated = true)]
		public string s;
	}
}
