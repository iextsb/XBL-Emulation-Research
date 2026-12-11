using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Web;
using System.Xml.Serialization;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.core.wiredata;

namespace xonline.common.service
{

    // Customize the behavior of serialization/deserialization of a field
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Field | AttributeTargets.Struct)]
    public class WireInfoAttribute : Attribute
    {

        public string SizeParam = null;

        // Contains the fixed size of the field annotated by this attribute (which must
        // be an array)
        int size = -1;
        public int ArraySize
        {
            get { return size; }
            set { Debug.Assert(value >= 0); size = value; }
        }

        public bool HexString = false;

        public bool Serialize = true;

        public bool PrintToString = true;

        public bool NullTerminate = false; // For strings, specifies that the on the wire format should be null-terminated

        public bool MaskString = false;

        public bool LimitString = false;   // specifies in ToString() if string length should be limited
                                           // actual limit is defined in the npdb setting wiredata_stringLimit

        public bool BigEndian = false;     // Indicates that the value on the wire is big endian (native for console) and
                                           // needs to be converted to little-endian

        public Type SerializeAs = null;    // Defines that the field or type should be serialized as another well-known wiredata
                                           // type.  The expectation is that the field has an implicit or explicit conversion
                                           // operator to the SerializeAs type.
        public long Max
        {
            get { return _max; }
            set { MaxSet = true; _max = value; }
        }

        public long Min
        {
            get { return _min; }
            set { MinSet = true; _min = value; }
        }

        public static WireInfoAttribute None = new WireInfoAttribute();

        private long _min = 0;
        private long _max = 0;
        public bool MaxSet = false;
        public bool MinSet = false;
        public String MinSchemaVersion
        {
            get { return VersionToString(MinSchemaVersionVal); }
            set { MinSchemaVersionVal = StringToVersion(value); }
        }

        public String MaxSchemaVersion
        {
            get { return VersionToString(MaxSchemaVersionVal); }
            set { MaxSchemaVersionVal = StringToVersion(value); }
        }

        public uint MinSchemaVersionVal = 0;
        public uint MaxSchemaVersionVal = UInt32.MaxValue;

        public static uint StringToVersion(String versionStr)
        {
            String[] split = versionStr.Split('.');
            if (split.Length != 2)
                throw new ArgumentException();

            return UInt32.Parse(split[0]) << 16 | UInt32.Parse(split[1]);
        }

        public static String VersionToString(uint version)
        {
            return String.Format("{0}.{1}", (version & 0xFFFF0000) >> 16, version & 0xFFFF);
        }

    }

    //public delegate void DebugTraceHandler(string field);

    // Subclass this to produce your own WireDataclass. All public fields will be
    // considered for serialization. Be careful to use only supported field types.
    public class WireData
    {
        // How much to indent nested object and array members when converting to a string
        public const byte C_INDENT = 2;

        public static DateTime MinDateTimeValue = DateTime.FromFileTimeUtc(0);

        //public static DebugTraceHandler fieldDelegate;

        //public static event DebugTraceHandler fieldTrace
        //{
        //    [MethodImpl(MethodImplOptions.Synchronized)]
        //    add
        //    {n
        //        fieldDelegate = (DebugTraceHandler)Delegate.Combine(fieldDelegate, value);
        //    }

        //    [MethodImpl(MethodImplOptions.Synchronized)]
        //    remove
        //    {
        //        fieldDelegate = (DebugTraceHandler)Delegate.Remove(fieldDelegate, value);
        //    }
        //}

        //
        // Read a bunch of bytes into a WireData object
        //
        public WireData ReadBytes(byte[] bytes)
        {
            return ReadStream(new MemoryStream(bytes, 0, bytes.Length, true, true));
        }

        //
        // Read a stream into a WireData object
        //
        public virtual WireData ReadStream(Stream stream)
        {
            // Create the reader, uses UTF8 decoding by default
            return ReadStream(new BinaryReader(stream));
        }

        // If set, you will need to manually provide array sizes when writing WireDatas
        protected bool manualArraySize = false;

        public bool ManualArraySize
        {
            get { return manualArraySize; }
        }

        //
        // Override the operator byte[] to allow assigning a WireData object directly to a byte array.
        //
        public static explicit operator byte[](WireData wiredata)
        {
            MemoryStream stream = new MemoryStream();
            wiredata.WriteStream(stream);

            return stream.ToArray();
        }

        // Adding ToArray, as writing an explicit cast looks a little odd.
        public byte[] ToArray()
        {
            return (byte[])this;
        }

        //
        // Serialize the object to obtain its size in bytes. This is SLOW!
        //
        public virtual int Size()
        {
            MemoryStream stream = new MemoryStream();
            WriteStream(stream);

            return (int)stream.Length;
        }

        public virtual int SerializedSize
        {
            get
            {
                WireDataSizeofDelegate sizedel =
                    WireDataSerializerCache.GetSerializerFor<WireDataSizeofDelegate>(this.GetType());
                return sizedel(this);
            }
        }

        public override string ToString()
        {
            return ToString(0);
        }

        public virtual string ToString(int indent)
        {
            StringBuilder sb = new StringBuilder();
            ToString(sb, indent);
            return sb.ToString();
        }

        public void ToString(StringBuilder sb, int indent)
        {
            WireDataToStringDelegate tostrdel =
                WireDataSerializerCache.GetSerializerFor<WireDataToStringDelegate>(this.GetType());
            tostrdel(this, sb, indent);
        }
        //
        // Log to the appropriate log area
        //
        protected string LogBinary(Stream stream)
        {
            string result = "";

            if (stream.CanSeek && stream.CanRead)
            {
                long position = stream.Position;
                long length = stream.Length;

                int bytesToRead = (int)(length - position);
                int bytesRead = 0;

                byte []     bytes = new byte[bytesToRead];

                while (bytesToRead > 0)
                {
                    int n = stream.Read(bytes, bytesRead, bytesToRead);

                    if (n == 0)
                    {
                        break;
                    }

                    bytesRead += n;
                    bytesToRead -=n;
                }

                string[]    lines = ByteConvert.ToFormattedStrings(bytes);

                foreach (string s in lines)
                {
                    Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, s);
                }

                // Put things back the way they were when we started
                stream.Seek(position, SeekOrigin.Begin);

            }
            else
            {
                result = "unsupported stream type.";
            }

            return result;
        }


        //
        // Log to the appropriate log area
        //
        protected string LogText()
        {
            string     delimiter = "\n";
            string []  lines = this.ToString(0).Split(delimiter.ToCharArray());

            foreach (string s in lines)
            {
                Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, s);
            }

            return "";
        }

        public static string GetHrName(HResult hr)
        {
            return hr.Name;
        }

        public static string MaskString(string value)
        {
            return String.IsNullOrEmpty(value) ? value : String.Empty.PadRight(value.Length, '*');
        }

        public static string LimitString(string value)
        {
            if (value == null)
            {
                return " null";
            }

            int length = Config.GetIntSetting(Setting.wiredata_stringLimit);

            if (length > 0 && value.Length > length)
            {
                value = value.Substring(0, length) + " (more ...)";
            }

            return value;
        }

        // This call is to clean up strings that may have
        // ArraySize set on them, which would pad the string with
        // extra nulls at the end of the string.
        public static string TrimNulls(string val)
        {
            if (String.IsNullOrEmpty(val))
            {
                return String.Empty;
            }

            int termPos = val.IndexOf('\0');
            if (termPos >= 0)
            {
                return val.Substring(0, termPos);
            }

            return val;
        }

        // Format a byte array as a hex string
        public static void ByteArrayToString(StringBuilder sb, byte[] bin, int indent, bool limit, bool mask)
        {
            if (bin == null)
            {
                sb.AppendLine(" null");
                return;
            }

            sb.AppendLine("byte[" + bin.Length + "] {");
            uint maxLines = UInt32.MaxValue;
            if (limit)
            {
                // 65 characters per line created by the convert function
                maxLines = (uint)Math.Min(1, Config.GetIntSetting(Setting.wiredata_stringLimit) / (65 + indent + C_INDENT));
            }

            string fill = String.Empty.PadRight(indent + C_INDENT);

            if (mask)
            {
                sb.Append(fill).AppendLine("**masked**");
            }
            else
            {
                Array.ForEach(ByteConvert.ToFormattedStrings(bin, maxLines), delegate(string s) { sb.AppendLine(fill + s); });
                if (maxLines < UInt32.MaxValue)
                {
                    sb.AppendLine(fill + "(more ...)");
                }
            }

            sb.AppendLine(String.Empty.PadRight(indent) + "}");
        }

        public void ValidateSchemaVersion()
        {
            WireDataValidateDelegate validatedel =
                WireDataSerializerCache.GetSerializerFor<WireDataValidateDelegate>(this.GetType());
            validatedel(this);            // Check current SchemaVersion against the one the Class expects
        }
        //
        // Write a WireData object to the given stream
        //
        public virtual void WriteStream(Stream stream)
        {
            // Create the writer, uses UTF8 encoding by default
            WriteStream(new BinaryWriter(stream));
        }

        private bool EncryptionRequired
        {
            get {
                WireDataEncryptionRequiredDelegate encDelegate =
                    WireDataSerializerCache.GetSerializerFor<WireDataEncryptionRequiredDelegate>(this.GetType());
                return encDelegate(this);
            }
        }

        // Serialize class into a BinaryWriter
        public virtual void WriteStream(BinaryWriter binaryWriter)
        {
#if false
            // Log text representation
            Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, "WireData Text Output: ");
            Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, LogText());
#endif
            WireDataWriteDelegate writeDelegate =
                WireDataSerializerCache.GetSerializerFor<WireDataWriteDelegate>(this.GetType());

            if (this.EncryptionRequired)
                WireDataEncrypt.Write(this, writeDelegate, binaryWriter);
            else {
                writeDelegate(this, binaryWriter);
            }

#if false
            // Log the binary output
            Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, "WireData Binary Output: ");
            Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, LogBinary(binaryWriter.BaseStream));
#endif
        }

        // Deserialize class from a BinaryReader
        public virtual WireData ReadStream(BinaryReader binaryReader)
        {
#if false
            // Log the input buffer
            Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, "WireData Binary Input:");
            Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, LogBinary(binaryReader.BaseStream));
#endif
            WireDataReadDelegate readDelegate =
                WireDataSerializerCache.GetSerializerFor<WireDataReadDelegate>(this.GetType());

            try
            {
                if (EncryptionRequired)
                {
                    // decrypt message and replace binary reader
                    binaryReader = WireDataDecrypt.Read(this, readDelegate, binaryReader);
                }

                readDelegate(this, binaryReader);
            }
            catch (EndOfStreamException e)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.WIREDATA_END_OF_STREAM, "Failed to read enough bytes for type " + GetType().Name, e);
            }
            catch (Exception e)
            {
                if ((e is XRLException) || (e is ExceptionWithoutEvent)) throw;
                HResult hr = XRLException.ToHResult(e, HResult.XONLINE_E_DESERIALIZATION_ERROR);
                throw new XRLException(hr, XEvent.Id.WIREDATA_DESERIALIZATION_ERROR, "Error deserializing request", e);
            }

#if false
            // Log text representation
            Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, "WireData Text Input: ");
            Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, LogText());
#endif
            return this;
        }

        public static uint MakeSchemaVersion(ushort major, ushort minor)
        {
            return (uint)major << 16 | (uint)minor;
        }

        // This is the version number of the latest schema. Must be the same as
        // XLIVE_SCHEMA_VERSION in xonline.xd in the client tree.
        public static readonly uint CurrentSchemaVersion = MakeSchemaVersion(7, 1);

        // Version of the schema to use for serializing/deserializing this object.

        [XmlIgnore]
        public uint SchemaVersion = CurrentSchemaVersion;

        public static uint GetSchemaVersion(HttpRequest req)
        {
            // Assume version 1.0 for back compat
            uint schemaVersion = MakeSchemaVersion(1, 0);

            String schemaVersionStr = req.Headers["X-Schema-Ver"];
            if (schemaVersionStr != null)
            {
                schemaVersion = WireInfoAttribute.StringToVersion(schemaVersionStr);
            }

            return schemaVersion;
        }
    }
}
