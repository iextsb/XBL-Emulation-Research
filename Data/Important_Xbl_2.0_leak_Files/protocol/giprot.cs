// 
// GIProt.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Game Instrumentation Service Integration
// Xbox Online Service
// 

using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

using xonline.common.service;


namespace xonline.common.protocol 
{
    public class GITypes
    {
        public const uint XONLINE_STAT_DATATYPE_MASK     = 0xF0000000;
        
        public const uint XONLINE_STAT_NULL              = 0x00000000;
        public const uint XONLINE_STAT_LONG              = 0x10000000;
        public const uint XONLINE_STAT_LONGLONG          = 0x20000000;
        public const uint XONLINE_STAT_DOUBLE            = 0x30000000;
        public const uint XONLINE_STAT_LPCWSTR           = 0x40000000;
        public const uint XONLINE_STAT_FLOAT             = 0x50000000;
        public const uint XONLINE_STAT_BINARY            = 0x60000000;
        public const uint XONLINE_STAT_DATETIME          = 0x70000000;
    }

    public class GIDefs
    {
        public const uint X_CONTEXT_PRESENCE            = 0x00008001;
        public const uint X_CONTEXT_GAME_TYPE           = 0x0000800A;
        public const uint X_CONTEXT_GAME_MODE           = 0x0000800B;
    }
    
    //
    // Basic Context name value pair. The value always corresponds to a localized label for display purposes
    //
    public class GIContext : WireData
    {
        public uint           Id;
        public uint           Value;

        public GIContext() { }
        public GIContext(uint id)
        {
            Id = id;
        }    
        public GIContext(uint id, uint value)
        {
            Id = id;
            Value = value;
        }

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            try
            {
                Id = binaryReader.ReadUInt32();
                Value = binaryReader.ReadUInt32();
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM,
                    XEvent.Id.COMMON_HACK_8, 
                    "Reached end of stream trying to read GIContext", e);
            }
            return this;
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(Id);
            binaryWriter.Write(Value);
        }

    }


    //
    // Property data for Game Instrumentation. This is the meat of how data is represented via instrumentation
    //
    public class GIProperty: WireData
    {
        public GIProperty() { }
        public GIProperty(uint id)
        {
            Id = id;

            switch(Id & GITypes.XONLINE_STAT_DATATYPE_MASK)
            {
            case GITypes.XONLINE_STAT_FLOAT:
                fValue = (float)0.0;
                break;
            
            case GITypes.XONLINE_STAT_DATETIME:
                dtValue = (DateTime)DateTime.UtcNow;
                break;
                
            case GITypes.XONLINE_STAT_DOUBLE:
                dValue = (double)0.0;
                break;
            
            case GITypes.XONLINE_STAT_LONG:
                nValue = (int)0;
                break;
            
            case GITypes.XONLINE_STAT_LONGLONG:
                lValue = (long)0;
                break;
            
            case GITypes.XONLINE_STAT_LPCWSTR:
                strValue = "";
                break;
            }            
        }    
        
        public GIProperty(uint id, float f)
        {
            Id = id;
            fValue = f;
            
            if ( (id & GITypes.XONLINE_STAT_FLOAT) != GITypes.XONLINE_STAT_FLOAT)
            {
                throw new ArgumentException("Property created with incorrect type mask specified");
            }
        }    
        public GIProperty(uint id, DateTime dt)
        {
            Id = id;
            dtValue = dt;
            
            if ((id & GITypes.XONLINE_STAT_DATETIME) != GITypes.XONLINE_STAT_DATETIME)
            {
                throw new ArgumentException("Property created with incorrect type mask specified");
            }
        }    
        public GIProperty(uint id, double d)
        {
            Id = id;
            dValue = d;

            if ( (id & GITypes.XONLINE_STAT_DOUBLE) != GITypes.XONLINE_STAT_DOUBLE)
            {
                throw new ArgumentException("Property created with incorrect type mask specified");
            }
        }    
        public GIProperty(uint id, int n)
        {
            Id = id;
            nValue = n;

            if ( (id & GITypes.XONLINE_STAT_LONG) != GITypes.XONLINE_STAT_LONG)
            {
                throw new ArgumentException("Property created with incorrect type mask specified");
            }
        }    
        public GIProperty(uint id, long l)
        {
            Id = id;
            lValue = l;

            if ( (id & GITypes.XONLINE_STAT_LONGLONG) != GITypes.XONLINE_STAT_LONGLONG)
            {
                throw new ArgumentException("Property created with incorrect type mask specified");
            }
        }    
        public GIProperty(uint id, string str)
        {
            Id = id;
            strValue = str;

            if ( (id & GITypes.XONLINE_STAT_LPCWSTR) != GITypes.XONLINE_STAT_LPCWSTR)
            {
                throw new ArgumentException("Property created with incorrect type mask specified");
            }
        }    
        public GIProperty(uint id, byte[] bin)
        {
            Id = id;
            binValue = bin;

            if ( (id & GITypes.XONLINE_STAT_BINARY) != GITypes.XONLINE_STAT_BINARY)
            {
                throw new ArgumentException("Property created with incorrect type mask specified");
            }
        }            
        
        
        //
        // Data exposed to SOAP for web services
        //
        [XmlAttribute]
        public uint Id;

        public object Value
        {
            get { return _value; }
            set { _value = value; } 
        }       


        //
        // Strongly typed accessors (these aren't serialized)
        //
        [XmlIgnore]
        public float fValue
        {
            get { return (float)_value; }
            set { _value = value; } 
        }
        [XmlIgnore]
        public DateTime dtValue
        {
            get { return (DateTime)_value; }
            set { _value = value; } 
        }
        [XmlIgnore]
        public double dValue
        {
            get { return (double)_value; }
            set { _value = value; } 
        }
        [XmlIgnore]
        public int nValue
        {
            get { return (int)_value; }
            set { _value = value; } 
        }
        [XmlIgnore]
        public long lValue
        {
            get { return (long)_value; }
            set { _value = value; } 
        }
        [XmlIgnore]
        public string strValue
        {
            get { return (string)_value; }
            set { _value = value; } 
        }
        [XmlIgnore]
        public byte[] binValue
        {
            get { return (byte[])_value; }
            set { _value = value; } 
        }
        

        //
        // Private data
        //
        protected object _value;
        

        //
        // Override default implementations of WireData methods for this class
        //
        public override WireData ReadStream(BinaryReader binaryReader)
        {
            int     len;
            
            Id = (uint)binaryReader.ReadInt32();          
            
            switch(Id & GITypes.XONLINE_STAT_DATATYPE_MASK)
            {
            case GITypes.XONLINE_STAT_FLOAT:
                fValue = binaryReader.ReadSingle();
                break;
            
            case GITypes.XONLINE_STAT_DATETIME:
                dtValue = DateTime.FromFileTimeUtc(binaryReader.ReadInt64());
                break;

            case GITypes.XONLINE_STAT_DOUBLE:
                dValue = binaryReader.ReadDouble();
                break;
            
            case GITypes.XONLINE_STAT_LONG:
                nValue = binaryReader.ReadInt32();
                break;
            
            case GITypes.XONLINE_STAT_LONGLONG:
                lValue = binaryReader.ReadInt64();
                break;
            
            case GITypes.XONLINE_STAT_LPCWSTR:
                len = binaryReader.ReadUInt16();
                strValue = Encoding.Unicode.GetString(binaryReader.ReadBytes(len));
                break;
                
            case GITypes.XONLINE_STAT_BINARY:
                len = binaryReader.ReadUInt16();
                binValue = binaryReader.ReadBytes(len);
                break;
            
            default:
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.COMMON_CODE_42, 
                    "Unrecgonized datatype: 0x" + (Id & GITypes.XONLINE_STAT_DATATYPE_MASK).ToString("x") + "! property id: " + Id);
            }

			return this;                                
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {            
            binaryWriter.Write(Id);
                
            switch(Id & GITypes.XONLINE_STAT_DATATYPE_MASK)
            {
            case GITypes.XONLINE_STAT_FLOAT:
                binaryWriter.Write(fValue);
                break;
            
            case GITypes.XONLINE_STAT_DATETIME:
                binaryWriter.Write(Convert.ToDateTime(dtValue).ToFileTimeUtc());
                break;
            
            case GITypes.XONLINE_STAT_DOUBLE:
                binaryWriter.Write(dValue);
                break;
            
            case GITypes.XONLINE_STAT_LONG:
                binaryWriter.Write(nValue);
                break;
                
            case GITypes.XONLINE_STAT_LONGLONG:
                binaryWriter.Write(lValue);
                break;
                
            case GITypes.XONLINE_STAT_LPCWSTR:
                {
                byte[] buf;
                
                buf = Encoding.Unicode.GetBytes(strValue);
                binaryWriter.Write((ushort)buf.Length);
                binaryWriter.Write(buf);
                }
                break;
                
            case GITypes.XONLINE_STAT_BINARY:
                binaryWriter.Write((ushort)binValue.Length);
                binaryWriter.Write(binValue);
                break;
            
            default:
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.COMMON_CODE_43, 
                    "Unexpected datatype: 0x" + (Id & GITypes.XONLINE_STAT_DATATYPE_MASK).ToString("x") + "! property id: " + Id);
            }
        }

        // 
        // Provide a formatted ToString method so that we can get good debug output in exceptions/events/logs
        //
        public override string ToString(int indent)
        {
            StringBuilder str = new StringBuilder();
            
            str.Append("\n" + "".PadLeft(indent) + "Id" + "=0x" + Id.ToString("x8"));                
            str.Append("\n" + "".PadLeft(indent) + "Value" + "=");
                
            switch(Id & GITypes.XONLINE_STAT_DATATYPE_MASK)
            {
            case GITypes.XONLINE_STAT_FLOAT:
                str.Append(fValue);
                break;
            
            case GITypes.XONLINE_STAT_DATETIME:
                str.Append(dtValue);
                break;
            
            case GITypes.XONLINE_STAT_DOUBLE:
                str.Append(dValue);
                break;
            
            case GITypes.XONLINE_STAT_LONG:
                str.Append(nValue);
                break;
                
            case GITypes.XONLINE_STAT_LONGLONG:
                str.Append(lValue);
                break;
                
            case GITypes.XONLINE_STAT_LPCWSTR:
                str.Append(strValue);
                break;
                
            case GITypes.XONLINE_STAT_BINARY:
                str.Append(ByteConvert.ToString(binValue));                    
                break;

            default:
                str.Append("null");
                break;
            }
            
            return str.ToString();
        }
    }
}

