// MsgDetails.cs
//
//  Message details protocol data
//

using System;
using System.IO;
using System.Text;
using System.Collections;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Notification
{
    /// <summary>
    /// Message details data (a collection of Message Properties)
    /// </summary>
    public class MsgDetails : WireData
    {
        // Protocol Data
        public ushort        propertiesLen;
        public ushort        propertyDataLen;
        public MsgProperty[] properties;
        public byte[]        propertyData;

        /// <summary>
        /// Better than Size with a capital S that lives in WireData
        /// </summary>
        public ushort size
        {
            get
            {
                if( _writePropList != null )
                {
                    return (ushort)(4 + (_writePropList.Count * MsgProperty.size) + _writeData.Length);
                }
                else
                {
                    return (ushort)(4 + (propertiesLen * MsgProperty.size) + propertyDataLen);
                }
            }
        }

        // Dynamic storage used by "AddProperty" methods.
        private ArrayList    _writePropList = null;
        private MemoryStream _writeData     = null;
        private BinaryWriter _writer        = null;

        /// <summary>
        /// Create a blank set of message details that's ready to have properties added.
        /// Use of static factory, allows default constructor used by input serialization
        /// to not have to create the dynamic storage crap
        /// </summary>
        public static MsgDetails CreateBlank()
        {
            MsgDetails details      = new MsgDetails();
            details._writePropList  = new ArrayList();
            details._writeData      = new MemoryStream();
            details._writer         = new BinaryWriter( details._writeData, Encoding.UTF8 );
            details.properties      = new MsgProperty[0];
            details.propertyData    = new byte[0];

            return details;
        }

        /// <summary>
        /// Output serializion overload that first loads portocol data member variable form
        /// dynamic storage variable use by AddPorperty methods before calling base version
        /// </summary>
        /// <param name="binaryWriter">Output serializer</param>
        public override void WriteStream( BinaryWriter binaryWriter )
        {
            properties   = (MsgProperty[]) _writePropList.ToArray( typeof( MsgProperty ) );
            propertyData = _writeData.ToArray();

            base.WriteStream( binaryWriter );
        }


        /// <summary>
        /// Add a wrapped property type, the data will be extracted
        /// from the extra bytes and put into the details by way of
        /// another AddProperty call with the stored type.
        /// </summary>
        public void AddProperty(MsgPropertyWrapped wrappedProperty)
        {
            BinaryReader reader = null;

            switch(wrappedProperty.type)
            {
                case XonPresNoti.MSG_PROP_TYPE_NULL:
                    AddProperty(wrappedProperty.tag);
                    break;

                case XonPresNoti.MSG_PROP_TYPE_I1:
                    AddProperty(wrappedProperty.tag, wrappedProperty.byteData);
                    break;

                case XonPresNoti.MSG_PROP_TYPE_I2:
                    AddProperty(wrappedProperty.tag, wrappedProperty.wordData);
                    break;;

                case XonPresNoti.MSG_PROP_TYPE_I4:
                    reader = wrappedProperty.GetReader();
                    AddProperty(wrappedProperty.tag, reader.ReadUInt32());
                    break;

                case XonPresNoti.MSG_PROP_TYPE_I8:
                    reader = wrappedProperty.GetReader();
                    AddProperty(wrappedProperty.tag, reader.ReadUInt64());
                    break;

                case XonPresNoti.MSG_PROP_TYPE_STRING:
                    reader = wrappedProperty.GetReader();
                    MsgPropertyString propString = new MsgPropertyString();
                    propString.ReadStream( reader );
                    AddProperty(wrappedProperty.tag, propString.s);
                    break;

                case XonPresNoti.MSG_PROP_TYPE_FILETIME:
                    reader = wrappedProperty.GetReader();
                    AddProperty(wrappedProperty.tag, DateTime.FromFileTime(reader.ReadInt64()));
                    break;

                case XonPresNoti.MSG_PROP_TYPE_BINARY:
                    reader = wrappedProperty.GetReader();
                    MsgPropertyBinary propBinary = new MsgPropertyBinary();
                    propBinary.ReadStream(reader);
                    AddProperty(wrappedProperty.tag, propBinary.data);
                    break;

                case XonPresNoti.MSG_PROP_TYPE_ATTACHMENT:
                    reader = wrappedProperty.GetReader();
                    MsgPropertyAttachment propAttach = new MsgPropertyAttachment();
                    propAttach.ReadStream( reader );
                    AddProperty(wrappedProperty.tag, propAttach.cbAttach, propAttach.dwFlags, propAttach.url);
                    break;

                case XonPresNoti.MSG_PROP_TYPE_BOOL:
                    AddProperty(wrappedProperty.tag, wrappedProperty.boolData);
                    break;

                case XonPresNoti.MSG_PROP_TYPE_STRING_ID:
                    reader = wrappedProperty.GetReader();
                    AddProperty(wrappedProperty.tag, reader.ReadUInt32());
                    break;

                default:
                    throw new Exception( "Can't convert wrapped property, invalid property type: " + wrappedProperty.type);
            }
        }

        /// <summary>
        /// Add an empty property
        /// </summary>
        /// <param name="tag">Property tag</param>
        public void AddProperty( ushort tag )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.data         = 0;

            _writePropList.Add( prop );
        }

        /// <summary>
        /// Add an 8-bit property
        /// </summary>
        /// <param name="tag">Property tag</param>
        /// <param name="u8">8-bit value</param>
        public void AddProperty( ushort tag, byte u8 )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.byteData     = u8;

            _writePropList.Add( prop );
        }

        /// <summary>
        /// Add a 16-bit property
        /// </summary>
        /// <param name="tag">Property tag</param>
        /// <param name="u16">16-bit value</param>
        public void AddProperty( ushort tag, ushort u16 )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.wordData     = u16;

            _writePropList.Add( prop );
        }

        /// <summary>
        /// Add a 32-bit property
        /// (Also works for String Server ID's)
        /// </summary>
        /// <param name="tag">Property tag</param>
        /// <param name="u32">32-bit value</param>
        public void AddProperty( ushort tag, uint u32 )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.offset       = (ushort)_writeData.Length;

            _writer.Write( u32 );
            _writePropList.Add( prop );
        }

        /// <summary>
        /// Add a 64-bit property
        /// </summary>
        /// <param name="tag">Property tag</param>
        /// <param name="u64">64-bit value</param>
        public void AddProperty( ushort tag, ulong u64 )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.offset       = (ushort)_writeData.Length;

            _writer.Write( u64 );
            _writePropList.Add( prop );
        }

        /// <summary>
        /// Add a string property
        /// </summary>
        /// <param name="tag">Property tag</param>
        /// <param name="sz">String value</param>
        public void AddProperty( ushort tag, string sz )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.offset       = (ushort)_writeData.Length;

            MsgPropertyString propString = new MsgPropertyString();
            propString.s = sz;

            propString.WriteStream( _writer );
            _writePropList.Add( prop );
        }

        /// <summary>
        /// Add a DataTime property
        /// </summary>
        /// <param name="tag">Property tag</param>
        /// <param name="dt">DateTime value</param>
        public void AddProperty( ushort tag, DateTime dt )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.offset       = (ushort)_writeData.Length;

            _writer.Write( dt.ToFileTime() );
            _writePropList.Add( prop );
        }

        /// <summary>
        /// Add a Binary Blob property
        /// </summary>
        /// <param name="tag">Property tag</param>
        /// <param name="blob">Binary array</param>
        public void AddProperty( ushort tag, byte[] blob )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.offset       = (ushort)_writeData.Length;

            MsgPropertyBinary propBinary = new MsgPropertyBinary();
            propBinary.data = blob;

            propBinary.WriteStream( _writer );
            _writePropList.Add( prop );
        }

        /// <summary>
        /// Add an Attachment property
        /// </summary>
        /// <param name="tag">Property tag</param>
        /// <param name="size"></param>
        /// <param name="flags"></param>
        /// <param name="url"></param>
        public void AddProperty( ushort tag, uint size, uint flags, string url )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.offset       = (ushort)_writeData.Length;

            MsgPropertyAttachment propAttachment = new MsgPropertyAttachment();
            propAttachment.cbAttach = size;
            propAttachment.dwFlags  = flags;
            propAttachment.url      = url;

            propAttachment.WriteStream( _writer );
            _writePropList.Add( prop );
        }

        /// <summary>
        /// Add a Bool property
        /// </summary>
        /// <param name="tag">Property tag</param>
        /// <param name="b">Bool value</param>
        public void AddProperty( ushort tag, bool b )
        {
            MsgProperty prop  = new MsgProperty();
            prop.wPropTag.tag = tag;
            prop.boolData     = b;

            _writePropList.Add( prop );
        }

        // Wraps binary property data blob for use by "Get" methodes
        private MemoryStream _propData = null;
        private BinaryReader _reader   = null;

        /// <summary>
        /// Input serialization that first loads up the protocol data members then set up
        /// buffer/reader wrapper for binary data blob
        /// </summary>
        /// <param name="binaryReader">Input serializer</param>
        /// <returns>Self</returns>
        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );

            _propData = new MemoryStream( propertyData );
            _reader   = new BinaryReader( _propData, Encoding.UTF8 );

            return this;
        }

        /// <summary>
        /// Checks if a Null type property is present.  Because this type of property has no data all
        /// we can do is see if it's there
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>true if property found and type is null</returns>
        public bool HasNullProperty( ushort tag )
        {
            try
            {
                byte index = GetPropertyIndex( tag );
                if( XonPresNoti.MSG_PROP_TYPE_NULL == properties[index].wPropTag.type )
                {
                    return true;
                }
            }
            catch( InvalidMsgPropertyException ) {}

            return false;
        }

        /// <summary>
        /// Returns the byte value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public byte GetByteProperty( ushort tag )
        {
            return (byte)GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_I1 );
        }

        /// <summary>
        /// Returns the word value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public ushort GetWordProperty( ushort tag )
        {
            return (ushort)GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_I2 );
        }

        /// <summary>
        /// Returns the dword value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public uint GetDwordProperty( ushort tag )
        {
            return (uint)GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_I4 );
        }

        /// <summary>
        /// Returns the qword value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public ulong GetQwordProperty( ushort tag )
        {
            return (ulong)GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_I8 );
        }

        /// <summary>
        /// Returns the string value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public string GetStringProperty( ushort tag )
        {
            return (string)GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_STRING );
        }

        /// <summary>
        /// Returns the DateTime value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public DateTime GetDateTimeProperty( ushort tag )
        {
            return (DateTime)GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_FILETIME );
        }

        /// <summary>
        /// Returns the byte array value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public byte[] GetBinaryProperty( ushort tag )
        {
            return (byte[])GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_BINARY );
        }

        /// <summary>
        /// Returns the Attachment info value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public MsgPropertyAttachment GetAttachmentProperty( ushort tag )
        {
            return (MsgPropertyAttachment)GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_ATTACHMENT );
        }

        /// <summary>
        /// Returns the boolean value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public bool GetBoolProperty( ushort tag )
        {
            return (bool)GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_BOOL );
        }

        /// <summary>
        /// Returns the String ID value of the property with the given tag
        /// </summary>
        /// <param name="index">Property tag</param>
        /// <returns>Value of property </returns>
        public uint GetStringIdProperty( ushort tag )
        {
            return (uint)GetPropertyData( GetPropertyIndex( tag ), XonPresNoti.MSG_PROP_TYPE_STRING_ID );
        }

        /// <summary>
        /// Finds the index of a given property tag in the properties list
        /// </summary>
        /// <param name="tag">Property Id</param>
        /// <returns>Index into properties list</returns>
        public byte GetPropertyIndex( ushort tag )
        {
            for( byte i = 0; i < properties.Length; ++i )
            {
                if( properties[i].wPropTag.tag == tag )
                {
                    return i;
                }
            }

            throw new InvalidMsgPropertyException( null, "Msg Prop "+tag.ToString( "X04" )+" Not Found" );
        }

        public MsgProperty GetProperty(ushort tag)
        {
            for(byte i = 0; i < properties.Length; ++i)
            {
                if(properties[i].wPropTag.tag == tag)
                {
                    return properties[i];
                }
            }
            throw new InvalidMsgPropertyException( null, "Msg Prop "+tag.ToString( "X04" )+" Not Found" );
        }

        /// <summary>
        /// Returns the value of the property at given index as the type indicated in the property tag
        /// </summary>
        /// <param name="index">Index into MsgProperty array</param>
        /// <returns>Value of property in type specified by index</returns>
        public object GetPropertyData( byte index, byte type )
        {
            if( index >= properties.Length )
                throw new ArgumentOutOfRangeException( "index" );

            if( type != properties[index].wPropTag.type )
            {
                throw new InvalidMsgPropertyException( properties[index],
                    "Msg Prop "+properties[index].wPropTag.tag.ToString( "X04" )+" Invalid - "+
                    "Expected type: "+type+", Got type: "+properties[index].wPropTag.type );
            }

            // Create the reader if it doesn't exist yet
            if(null == _reader)
            {
                _propData = new MemoryStream( propertyData );
                _reader   = new BinaryReader( _propData, Encoding.UTF8 );
            }

            switch( type )
            {
                case XonPresNoti.MSG_PROP_TYPE_NULL:
                    throw new Exception( "Can't Get Property Data, Null properties have no value" );

                case XonPresNoti.MSG_PROP_TYPE_I1:
                    return properties[index].byteData;

                case XonPresNoti.MSG_PROP_TYPE_I2:
                    return properties[index].wordData;

                case XonPresNoti.MSG_PROP_TYPE_I4:
                    _reader.BaseStream.Seek( properties[index].offset, SeekOrigin.Begin );
                    return _reader.ReadUInt32();

                case XonPresNoti.MSG_PROP_TYPE_I8:
                    _reader.BaseStream.Seek( properties[index].offset, SeekOrigin.Begin );
                    return _reader.ReadUInt64();

                case XonPresNoti.MSG_PROP_TYPE_STRING:
                    _reader.BaseStream.Seek( properties[index].offset, SeekOrigin.Begin );
                    MsgPropertyString propString = new MsgPropertyString();
                    propString.ReadStream( _reader );
                    return propString.s;

                case XonPresNoti.MSG_PROP_TYPE_FILETIME:
                    _reader.BaseStream.Seek( properties[index].offset, SeekOrigin.Begin );
                    return DateTime.FromFileTime( _reader.ReadInt64() );

                case XonPresNoti.MSG_PROP_TYPE_BINARY:
                    _reader.BaseStream.Seek( properties[index].offset, SeekOrigin.Begin );
                    MsgPropertyBinary propBinary = new MsgPropertyBinary();
                    propBinary.ReadStream( _reader );
                    return propBinary.data;

                case XonPresNoti.MSG_PROP_TYPE_ATTACHMENT:
                    _reader.BaseStream.Seek( properties[index].offset, SeekOrigin.Begin );
                    MsgPropertyAttachment propAttach = new MsgPropertyAttachment();
                    propAttach.ReadStream( _reader );
                    return propAttach;

                case XonPresNoti.MSG_PROP_TYPE_BOOL:
                    return properties[index].boolData;

                case XonPresNoti.MSG_PROP_TYPE_STRING_ID:
                    _reader.BaseStream.Seek( properties[index].offset, SeekOrigin.Begin );
                    return _reader.ReadUInt32();

                default:
                    throw new Exception( "Can't Get Property, Invalid Prop Type: "+properties[index].wPropTag.type );
            }
        }
    }
}

