using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.LiveService;

namespace ServerTestFramework.LiveService.Matchmaking
{
	/// <summary>
	/// This class is used to represent both attributes in schema AND
	/// search parameters in the search requests.
	/// In Xenon: 
	///	Search Parameters:	int32/int64/float32/float64/dateTime are allowed, while string and blobs are not.
	///	Session Attributes: string/int32/int64/float32/float64/dateTime/null are allowed, blobs are not.
	///	Search Results: same as Session Attributes.
	/// </summary>
    public sealed class XRLXeAttribParam : XrlAttributeBase, IDeepCloneable
	{
		//public XRLXeAttribParamID		aID;
		public uint						attribParamID;
		public XRLXeAttribParamValue	aValue;

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(attribParamID);
			aValue.WriteStream(binaryWriter);
		}

        public override uint CalculateSize()
        {
            switch(attribParamID & Constants.X_ATTRIBUTE_DATATYPE_MASK)
            {
                case Constants.X_ATTRIBUTE_DATATYPE_INTEGER:
                    return (uint)4 + 8;
                case Constants.X_ATTRIBUTE_DATATYPE_STRING:
                    return (uint)4 + 2 + ((XRLXeStringValue)aValue).strValueLen;
                case Constants.X_ATTRIBUTE_DATATYPE_BLOB:
                    return (uint)4 + 2 + ((XRLXeBlobValue)aValue).blobLen;
                case Constants.X_ATTRIBUTE_DATATYPE_NULL:
                    return (uint)4;
                default:
                    throw new Exception("Unknown datatype in attribute ID: 0x" + attribParamID.ToString("x"));
            }
        }

		// default constructor needs by readValue in wiredata.cs
		public XRLXeAttribParam()
		{
			//aID = new XRLXeAttribParamID(0);
			attribParamID = 0;
			aValue = null;
		}

		public XRLXeAttribParam(uint ID, XRLXeAttribParamValue paramValue)
		{
			attribParamID = ID;
            aValue = (XRLXeAttribParamValue)paramValue.DeepClone();
		}

        // Overloaded constructors for easy wiredata param construction
        public XRLXeAttribParam(uint ID, int intValue)
        {
            attribParamID = ID;
            aValue = new XRLXeIntValue((long)intValue);
        }
        public XRLXeAttribParam(uint ID, uint intValue)
        {
            attribParamID = ID;
            aValue = new XRLXeIntValue((long)intValue);
        }
        public XRLXeAttribParam(uint ID, long intValue)
        {
            attribParamID = ID;
            aValue = new XRLXeIntValue((long)intValue);
        }
        public XRLXeAttribParam(uint ID, ulong intValue)
        {
            attribParamID = ID;
            aValue = new XRLXeIntValue((long)intValue);
        }
        public XRLXeAttribParam(uint ID, bool intValue)
        {
            attribParamID = ID;
            aValue = new XRLXeIntValue((long)(intValue ? 1 : 0));
        }
        public XRLXeAttribParam(uint ID, float floatValue)
        {
            attribParamID = ID;
            aValue = new XRLXeFloatValue(floatValue);
        }
        public XRLXeAttribParam(uint ID, double doubleValue)
        {
            attribParamID = ID;
            aValue = new XRLXeDoubleValue(doubleValue);
        }
        public XRLXeAttribParam(uint ID, string strValue)
        {
            attribParamID = ID;
            aValue = new XRLXeStringValue(strValue);
        }

        public XRLXeAttribParam(uint ID, byte[] binValue)
        {
            attribParamID = ID;
            aValue = new XRLXeBlobValue(binValue);
        }

		public object DeepClone()
		{
			// Start with a shallow clone to avoid WireData::.ctor
			XRLXeAttribParam clone = (XRLXeAttribParam)this.MemberwiseClone();
			//clone.aID = (XRLXeAttribParamID)this.aID.DeepClone();
			clone.aValue = (XRLXeAttribParamValue)this.aValue.DeepClone();
			return(clone);
		}

		public override WireData ReadStream(BinaryReader binaryReader)
		{
			//aID.ReadStream(binaryReader);
			attribParamID = binaryReader.ReadUInt32();
			if ((attribParamID & Constants.X_ATTRIBUTE_DATATYPE_MASK) == Constants.X_ATTRIBUTE_DATATYPE_INTEGER) 
			{
				if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_UINT32 ||
					((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_UINT64))
					aValue = new XRLXeIntValue();
				else if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_FLOAT32)
					aValue = new XRLXeFloatValue();
				else if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_FLOAT64)
					aValue = new XRLXeDoubleValue();
				else if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_DATETIME)
					aValue = new XRLXeDateTimeValue();
				else if((attribParamID & Constants.X_ATTRIBUTE_XE_SUBTYPE_MASK) == Constants.X_ATTRIBUTE_XE_SUBTYPE_CONTEXT)
					aValue = new XRLXeIntValue();
			}
			else if ((attribParamID & Constants.X_ATTRIBUTE_DATATYPE_MASK) == Constants.X_ATTRIBUTE_DATATYPE_STRING)
			{
				aValue = new XRLXeStringValue();
			}
			else if ((attribParamID & Constants.X_ATTRIBUTE_DATATYPE_MASK) == Constants.X_ATTRIBUTE_DATATYPE_NULL)
			{
				aValue = new XRLXeNullValue();
			}
			aValue.ReadStream(binaryReader);
			return this;
		}
            
            public override string ToString() {
                return "attrib:0x" + attribParamID.ToString("X") + ", value:" + aValue.ToString();
            }

            //if this is a numeric type, set the value to the parameter.  Throws exception
            //otherwise.  This is a passthrough to the paramValue's implementation.
            public void SetNumericValue(double value) {
                this.aValue.SetNumericValue(value);
            }

	}

	public abstract class XRLXeAttribParamValue : WireData, IDeepCloneable
	{
            public abstract object DeepClone();
            //if this is a numeric type, set the value to the parameter.  If this is not a numeric
            //type, throw a ClassCastException.  Int types will floor the argument.
            public void SetNumericValue(double value) {
                if (this is XRLXeIntValue) {
                    ((XRLXeIntValue) this).intValue = (long) value;
                } else if (this is XRLXeFloatValue) {
                    ((XRLXeFloatValue) this).fValue = (float) value;
                } else if (this is XRLXeDoubleValue) {
                    ((XRLXeDoubleValue) this).dValue = (double) value;
                } else {
                    throw new InvalidCastException("Exception in attempting to setNumericValue--This XRLXeAttribParamValue is not numeric!");
                }
            }

            //return the numeric value for this XRLXeAttribParamValue.
            public double GetNumericValue() {
                if (this is XRLXeIntValue) {
                    return ((XRLXeIntValue) this).intValue;
                } else if (this is XRLXeFloatValue) {
                    return ((XRLXeFloatValue) this).fValue;
                } else if (this is XRLXeDoubleValue) {
                    return ((XRLXeDoubleValue) this).dValue;
                } else {
                    throw new InvalidCastException("Exception in attempting to getNumericValue--This XRLXeAttribParamValue is not numeric!");
                }
            }


            //overloaded operator so we can add params.  Only add params of the same
            //type, and only double + double, float + float, and int + int.  Mismatched types or date/string
            //subtractions will cause run+time exceptions!
            public static XRLXeAttribParamValue operator +(XRLXeAttribParamValue param1, XRLXeAttribParamValue param2) {
                if ((param1 is XRLXeIntValue) && (param2 is XRLXeIntValue)) {
                    return new XRLXeIntValue(((XRLXeIntValue) param1).intValue + ((XRLXeIntValue)param2).intValue);
                } else if ((param1 is XRLXeFloatValue) && (param2 is XRLXeFloatValue)) {
                    return new XRLXeFloatValue(((XRLXeFloatValue) param1).fValue + ((XRLXeFloatValue)param2).fValue);
                } else if ((param1 is XRLXeDoubleValue) && (param2 is XRLXeDoubleValue)) {
                    return new XRLXeDoubleValue(((XRLXeDoubleValue) param1).dValue + ((XRLXeDoubleValue)param2).dValue);
                } else {
                    throw new InvalidCastException("Exception in attempting to add--Either mismatched or non-numeric XRLXeAttribParamValue types!");
                }
            }

            //overloaded operator so we can subtract params.  Only subtract params of the same
            //type, and only double - double, float - float, and int - int.  Mismatched types or date/string
            //subtractions will cause run-time exceptions!
            public static XRLXeAttribParamValue operator -(XRLXeAttribParamValue param1, XRLXeAttribParamValue param2) {
                if ((param1 is XRLXeIntValue) && (param2 is XRLXeIntValue)) {
                    return new XRLXeIntValue(((XRLXeIntValue) param1).intValue - ((XRLXeIntValue)param2).intValue);
                } else if ((param1 is XRLXeFloatValue) && (param2 is XRLXeFloatValue)) {
                    return new XRLXeFloatValue(((XRLXeFloatValue) param1).fValue - ((XRLXeFloatValue)param2).fValue);
                } else if ((param1 is XRLXeDoubleValue) && (param2 is XRLXeDoubleValue)) {
                    return new XRLXeDoubleValue(((XRLXeDoubleValue) param1).dValue - ((XRLXeDoubleValue)param2).dValue);
                } else {
                    throw new InvalidCastException("Exception in attempting to subtract--Either mismatched or non-numeric XRLXeAttribParamValue types!");
                }
            }


            //The following two convert to double before the compare.
            //overloaded operator so we can compare params.
            public static bool operator >(XRLXeAttribParamValue param1, XRLXeAttribParamValue param2) {
                return (param1.GetNumericValue() > param2.GetNumericValue());
            }

            //overloaded operator so we can compare params.
            public static bool operator <(XRLXeAttribParamValue param1, XRLXeAttribParamValue param2) {
                return (param1.GetNumericValue() < param2.GetNumericValue());
            }

	}

	/// <summary>
	/// can be used represent both int32 and int64 values
	/// </summary>
	public class XRLXeIntValue : XRLXeAttribParamValue
	{
		public long			intValue;

		/// <summary>
		/// create an intParam with specified value
		/// </summary>
		/// <param name="val"></param>
		public XRLXeIntValue(long val)
		{
			intValue = val;
		}

		public XRLXeIntValue()
		{
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(intValue);
		}

		public override object DeepClone()
		{
			// Value type only, built-in shallow clone is fine
			return(this.MemberwiseClone());
		}

                public override string ToString()
                {
                    return intValue.ToString();
                }
	}
	public class XRLXeFloatValue : XRLXeAttribParamValue
	{
        // To avoid breaking the Xbox 1 protocol, which didn't support floats, a special bitmask
        // is used to detect a float by the Xenon code, but the legacy Xbox 1 code still wants to
        // read it in as a 64-bit unsigned int, so padding to 64 bits on the wire is necessary.
		public float			fValue;
		public int				padTo64Bits = 0;

		/// <summary>
		/// create an intParam with specified value
		/// </summary>
		/// <param name="val"></param>
		public XRLXeFloatValue(float val)
		{
			fValue = val;
		}

		public XRLXeFloatValue()
		{
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(fValue);
            binaryWriter.Write(padTo64Bits);
		}

		public override object DeepClone()
		{
			// Value type only, built-in shallow clone is fine
			return(this.MemberwiseClone());
		}

                public override string ToString()
                {
                    return fValue.ToString();
                }

	}

	public class XRLXeDoubleValue : XRLXeAttribParamValue
	{
		public double			dValue;

		/// <summary>
		/// create an intParam with specified value
		/// </summary>
		/// <param name="val"></param>
		public XRLXeDoubleValue(double val)
		{
			dValue = val;
		}

		public XRLXeDoubleValue()
		{
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(dValue);
		}

		public override object DeepClone()
		{
			// Value type only, built-in shallow clone is fine
			return(this.MemberwiseClone());
		}

                public override string ToString()
                {
                    return dValue.ToString();
                }

	}

	public class XRLXeStringValue : XRLXeAttribParamValue
	{
		private ushort	_strValueLen;
		private string	_strValue;
        public ushort strValueLen
        {
            get {
                return _strValueLen;
            }
        }
        public string strValue
        {
            set {
                _strValue = value;

                if(null == value)
                {
                    _strValueLen = 1;
                }
                else
                {
                    byte []utf8 = Encoding.UTF8.GetBytes(_strValue);
                    if((utf8.Length + 1) > ushort.MaxValue)
                    {
                        throw new ArgumentException("String value + nul byte will overflow the protocol length specifier");
                    }
                    _strValueLen = (ushort)(utf8.Length + 1);
                }
            }
            get {
                return _strValue;
            }
        }

		/// <summary>
		/// create a stringParam with specified string value
		/// </summary>
		/// <param name="val"></param>
		public XRLXeStringValue(string val)
		{
            if(val.EndsWith("\0"))
            {
                // Skip explicit measurement, many tests
                // pass in "abc\0"
                _strValue = val;
                _strValueLen = (ushort)val.Length;
            }
            else
            {
		        strValue = val;	
            }
		}

		public XRLXeStringValue()
		{
            strValue = null;
		}

        // special constructor to allow invalid wiredata
        public XRLXeStringValue(string strValue, ushort strValueLen)
        {
            _strValue = strValue;
            _strValueLen = strValueLen;
        }

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			if (_strValue == null)
			{
                // Even empty strings should have a nul byte in the protocol unless
                // we've been told to not send it (for negative cases)
                binaryWriter.Write(_strValueLen);
				if(_strValueLen > 0)
                {
                    binaryWriter.Write((byte)0);
                }
			}
			else
			{
				binaryWriter.Write(_strValueLen);
                byte[] utf8 = Encoding.UTF8.GetBytes(_strValue);
				binaryWriter.Write(utf8);

                // If the string has not be explicitly terminated by the constructor or has
                // been left intentionally without room for the null (negative case constructor)
                // do not write the nul.
                if(!_strValue.EndsWith("\0") && _strValueLen == (utf8.Length + 1))
                {
                    binaryWriter.Write((byte)0);
                }
			}
		}

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            _strValueLen = binaryReader.ReadUInt16();
            byte []utf8 = binaryReader.ReadBytes(_strValueLen);
            _strValue = Encoding.UTF8.GetString(utf8);

            return this;
        }

		public override object DeepClone()
		{
			// Start with a shallow clone
			XRLXeStringValue clone = (XRLXeStringValue)this.MemberwiseClone();
			// Can't use String.Clone():  "The return value is not an independent copy of this instance;
			// it is simply another view of the same data."
			clone._strValue = null == _strValue ? null : string.Copy(this._strValue);
			return(clone);
		}

                public override string ToString()
                {
                    return _strValue;
                }

	}

    public class XRLXeBlobValue : XRLXeAttribParamValue
    {
        public ushort blobLen;
        public byte[] blob;

        public XRLXeBlobValue()
        {
        }

        public XRLXeBlobValue(byte[] blob)
        {
            if(null == blob)
            {
                blobLen = 0;
                this.blob = null;
            }
            else
            {
                blobLen = (ushort) blob.Length; //this better be smaller than a ushort!
                this.blob = new byte[blobLen];
                Array.Copy(blob, this.blob, blobLen);
            }
        }

        //if for some reason you wanted to not use all of the array in a blob for the attrib.
        //Disabled for now.  Who would use this?
        private XRLXeBlobValue(byte[] blob, ushort len)
        {
            blobLen = len;
            this.blob = new byte[blobLen];
            Array.Copy(blob, this.blob, blobLen);
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(blobLen);

            if(null != blob)
            {
                binaryWriter.Write(blob);
            }
        }

        public override object DeepClone()
        {
            byte []cloneBlobData = new byte[blob.Length];

            Array.Copy(blob, cloneBlobData, blob.Length);
            XRLXeBlobValue clone = new XRLXeBlobValue(cloneBlobData, blobLen);

            return clone;
        }

        public override string ToString()
        {
            string val = "0x";
            for (int i=0; i< blobLen; i++) {
                val += blob[i].ToString("X");
            }
            return val;
        }

    }

    public class XRLXeDateTimeValue : XRLXeAttribParamValue
    {
        public long			dateValue;

		/// <summary>
		/// create an intParam with specified value
		/// </summary>
		/// <param name="val"></param>
		public XRLXeDateTimeValue(long val)
		{
			dateValue = val;
		}

		public XRLXeDateTimeValue()
		{
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(dateValue);
		}

		public override object DeepClone()
		{
			// Value type only, built-in shallow clone is fine
			return(this.MemberwiseClone());
		}

                public override string ToString()
                {
                    return dateValue.ToString(); //convert to readable time someday.  what format is it?
                }


	}

	public class XRLXeNullValue : XRLXeAttribParamValue
	{
		public XRLXeNullValue()
		{
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
		}

		public override object DeepClone()
		{
			// Value type only, built-in shallow clone is fine
			return(this.MemberwiseClone());
		}
                public override string ToString()
                {
                    return "nullValue";
                }
	}
}
