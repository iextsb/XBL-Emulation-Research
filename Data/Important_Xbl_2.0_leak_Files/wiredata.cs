using System;
using System.Reflection;
using System.Collections;
using System.IO;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Web;
using System.Xml.Serialization;

using xonline.common.config;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.WireDataBin)]
[assembly: XomAreaDefinition(XomAreaName.WireDataTxt)]

namespace xonline.common.service.reflection
{

    //
    // Attribute placed on fields of a class derived from WireData to add context to the field in order to serialize it
    //
    [ComVisible(false)]
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Field)]
    public class WireInfoAttribute : Attribute
    {
        public int      ArraySize = -1;

        public string   SizeParam = null;

        public bool     HexString = false;

        public bool     Serialize = true;

        public bool     NullTerminate = false; // For strings, specifies that the on the wire format should be null-terminated

        public bool     MaskString = false;

        public bool     LimitString = false;   // specifies in ToString() if string length should be limited
                                               // actual limit is defined in the npdb setting wiredata_stringLimit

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


        private long   _min       = 0;
        private long   _max       = 0;
        public bool   MaxSet      = false;
        public bool   MinSet      = false;

        public String   MinSchemaVersion
        {
            get { return VersionToString(MinSchemaVersionVal); }
            set { MinSchemaVersionVal = StringToVersion(value); }
        }

        public String   MaxSchemaVersion
        {
            get { return VersionToString(MaxSchemaVersionVal); }
            set { MaxSchemaVersionVal = StringToVersion(value); }
        }

        public uint     MinSchemaVersionVal = 0;
        public uint     MaxSchemaVersionVal = UInt32.MaxValue;

        public static uint StringToVersion(String versionStr)
        {
            String[] split = versionStr.Split('.');
            if (split.Length != 2)
                throw new ArgumentException();

            return UInt32.Parse(split[0]) << 16 | UInt32.Parse(split[1]);
        }

        public static String VersionToString(uint version)
        {
            return String.Format("{0}.{1}", ( version & 0xFFFF0000 ) >> 16, version & 0xFFFF);
        }
    }


    //
    // Wire Protocol objects should inherit from WireData to assume serialization and deserialization properties
    //
    [ComVisible(false)]
    public class WireData
    {
        // Setting this to true will dump WireData info as it's being written to a stream
        public static bool  DumpDiagnosticInfo = false;

        public static uint MakeSchemaVersion(ushort major, ushort minor)
        {
            return (uint)major << 16 | (uint)minor;
        }

        // DO NOT CHANGE THIS VALUE MANUALLY!
        //
        // It is derived from the version in wiredatacg.cs now, so please change that value only when
        // updating it to be the latest version.
        //
        public static readonly uint CurrentSchemaVersion = xonline.common.service.WireData.CurrentSchemaVersion;

        // Version of the schema to use for serializing/deserializing this object.
        [XmlIgnore]
        public uint SchemaVersion = CurrentSchemaVersion;

        // If set, you will need to manually provide array sizes when writing WireDatas
        protected bool      ManualArraySize = false;


        //
        // When going through the reflection data for a type, we downconvert the type data
        //  from the native object format to an integer representation so that we can use
        //  switch statements during serialization and deserialization.
        //
        enum TypeData
        {
            TD_BOOLEAN,
            TD_BYTE,
            TD_BYTE_ARRAY,
            TD_CHAR,
            TD_DECIMAL,
            TD_DOUBLE,
            TD_SHORT,
            TD_INT,
            TD_LONG,
            TD_SBYTE,
            TD_FLOAT,
            TD_USHORT,
            TD_UINT,
            TD_ULONG,
            TD_STRING,
            TD_DATETIME,
            TD_WIREDATA,
            TD_GUID,
            TD_UNSUPPORTED
        };


        //
        // The WireTypeInfo
        //
        private class WireTypeInfo
        {
            // Convert the type data to a friendly enum for perf
            public TypeData[]   fieldType = null;
            public FieldInfo[]  fields = null;
            public WireInfoAttribute[] wireInfo = null;
            public WireInfoAttribute myWireInfo = null;

            // Cache which fields are arrays for perf
            public bool[]       fIsArray = null;

            // These values are used to connect array types
            //  to the field that specifies the length of the field
            //  use forward to find the length field from the array field
            //  use reverse to fine the array field from the length field
            public int[]        forward = null;
            public int[]        reverse = null;

            public WireTypeInfo(int size)
            {
                fieldType = new TypeData[size];

                wireInfo = new WireInfoAttribute[size];

                fIsArray = new bool[size];

                forward = new int[size];
                reverse = new int[size];

                for (int i = 0; i < size; i++)
                {
                    fieldType[i] = TypeData.TD_UNSUPPORTED;

                    fIsArray[i] = false;

                    forward[i] = -1;
                    reverse[i] = -1;
                }
            }
        }

        private static void ListFieldsInSubclasses(Type type, ArrayList outlist)
        {
            if (type == typeof(WireData))
            {
                return;
            }

            ListFieldsInSubclasses(type.BaseType, outlist);

            FieldInfo[] fieldsRaw = type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            for (int i = 0; i < fieldsRaw.Length; i++)
            {
                outlist.Add(fieldsRaw[i]);
            }
        }

        //
        // The actual WireTypeInfo cache of all WireData types in the current assembly
        //
        private static Hashtable wireTypeInfoCache = new Hashtable();
        private static ReaderWriterLock rwlWireTypeInfoCache = new ReaderWriterLock();
        private const int LockTimeout = 30000;

        //
        // We do all the reflection processing once per type and cache
        // it in the wireTypeInfoCache hash table above.
        //
        private WireTypeInfo GetWireTypeInfo()
        {
            WireTypeInfo index = null;
            Type t = GetType();
            rwlWireTypeInfoCache.AcquireReaderLock(LockTimeout);
            try
            {
                // Do the quick check first to see if this type has already been initialized
                index = (WireTypeInfo)wireTypeInfoCache[t];
                if (index != null)
                {
                    return index;
                }

                // upgrade to a writer lock
                LockCookie lc = rwlWireTypeInfoCache.UpgradeToWriterLock(LockTimeout);
                try
                {
                    // Check to see if this WireData has already been initialized.
                    // If we blocked on the lock, the first thread to
                    // finish the operation makes the rest irrelevant.
                    index = (WireTypeInfo)wireTypeInfoCache[t];
                    if (index != null)
                    {
                        return index;
                    }

                    ArrayList fieldsList = new ArrayList();
                    ListFieldsInSubclasses(GetType(), fieldsList);
                    FieldInfo[] fields = fieldsList.ToArray(typeof(FieldInfo)) as FieldInfo[];

                    // Index this WireData derivative
                    index = new WireTypeInfo(fields.Length);

                    // Cache fields for later
                    index.fields = fields;

                    // Cache 'my' WireInfo, of this type, for later
                    index.myWireInfo = GetWireInfo(GetType());

                    for (int i = 0; i < index.fields.Length; i++)
                    {
                        FieldInfo           field = index.fields[i];
                        Type                type = field.FieldType;

                        index.wireInfo[i] = GetWireInfo(field);

                        if (type.IsArray || type == typeof(string))
                        {
                            index.fIsArray[i] = true;

                            // Get the base type of the array
                            if (type.IsArray)
                            {
                                type = type.GetElementType();
                            }

                            // Find the length specifier and setup the forward/reverse indexers
                            // but only if we actually intend to serialize this field at some
                            // point in the future
                            if (index.wireInfo[i].Serialize == true)
                            {
                                if (index.wireInfo[i].ArraySize == -1)
                                {
                                    string sizeParamName = index.wireInfo[i].SizeParam;
                                    if (sizeParamName == null)
                                    {
                                        sizeParamName = field.Name + "Len";
                                    }

                                    int j;
                                    for (j = 0; j < i; j++)
                                    {
                                        if (index.fields[j].Name == sizeParamName)
                                        {
                                            break;
                                        }
                                    }

                                    if (j == i)
                                    {
                                        throw new Exception("Field \"" + field.Name + "\" must have either an ArraySize, a SizeParam or there must be a field named \"" + field.Name + "Len\".");
                                    }

        // Something we should enable post-tsunami..
        //#if DEBUG
        //                            if (index.wireInfo[j].MaxSet == false)
        //                            {
        //                            }
        //#endif


                                    index.forward[i] = j;
                                    index.reverse[j] = i;
                                }
                                else
                                {
                                    if (index.wireInfo[i].SizeParam != null)
                                    {
                                        throw new Exception("Field \"" + field.Name + "\" can not have both a SizeParam and an ArraySize.");
                                    }
                                }
                            }
                        }

                        // Convert the FieldType info into our private enum
                        TypeData    td = TypeData.TD_UNSUPPORTED;
                        bool        fHex = false;

                        if (type.IsSubclassOf(typeof(Enum)))
                        {
                            type = Enum.GetUnderlyingType(type);
                        }

                        if (type == typeof(bool))
                        {
                            td = TypeData.TD_BOOLEAN;
                        }
                        else if (type == typeof(byte))
                        {
                            if(index.fIsArray[i])
                            {
                                td = TypeData.TD_BYTE_ARRAY;
                            }
                            else
                            {
                                td = TypeData.TD_BYTE;
                                fHex = index.wireInfo[i].HexString;
                            }
                        }
                        else if (type == typeof(char))
                        {
                            td = TypeData.TD_CHAR;
                        }
                        else if (type == typeof(decimal))
                        {
                            td = TypeData.TD_DECIMAL;
                        }
                        else if (type == typeof(double))
                        {
                            td = TypeData.TD_DOUBLE;
                        }
                        else if (type == typeof(short))
                        {
                            td = TypeData.TD_SHORT;
                            fHex = index.wireInfo[i].HexString;
                        }
                        else if (type == typeof(int))
                        {
                            td = TypeData.TD_INT;
                            fHex = index.wireInfo[i].HexString;
                        }
                        else if (type == typeof(long))
                        {
                            td = TypeData.TD_LONG;
                            fHex = index.wireInfo[i].HexString;
                        }
                        else if (type == typeof(sbyte))
                        {
                            td = TypeData.TD_SBYTE;
                        }
                        else if (type == typeof(float))
                        {
                            td = TypeData.TD_FLOAT;
                        }
                        else if (type == typeof(ushort))
                        {
                            td = TypeData.TD_USHORT;
                            fHex = index.wireInfo[i].HexString;
                        }
                        else if (type == typeof(uint))
                        {
                            td = TypeData.TD_UINT;
                            fHex = index.wireInfo[i].HexString;
                        }
                        else if (type == typeof(ulong))
                        {
                            td = TypeData.TD_ULONG;
                            fHex = index.wireInfo[i].HexString;
                        }
                        else if (type == typeof(string))
                        {
                            td = TypeData.TD_STRING;
                        }
                        else if (type == typeof(DateTime))
                        {
                            td = TypeData.TD_DATETIME;
                        }
                        else if (type == typeof(Guid))
                        {
                            td = TypeData.TD_GUID;
                        }
                        else if (type.IsSubclassOf(typeof(WireData)))
                        {
                            td = TypeData.TD_WIREDATA;
                        }

                        if (td == TypeData.TD_UNSUPPORTED)
                        {
                            throw new Exception("Type \"" + type.ToString() + "\" not supported.");
                        }

                        index.fieldType[i] = td;

                        if (fHex != index.wireInfo[i].HexString)
                        {
                            throw new Exception("Type \"" + type.ToString() + "\" cannot be output in hexadecimal.");
                        }

                    }

                    wireTypeInfoCache.Add(GetType(), index);
                    return index;
                }
                finally
                {
                    rwlWireTypeInfoCache.DowngradeFromWriterLock(ref lc);
                }
            }
            finally
            {
                rwlWireTypeInfoCache.ReleaseReaderLock();
            }
        }

        //
        // Retrieve the WireInfo attributes from the memberinfo specified
        //
        private WireInfoAttribute GetWireInfo(MemberInfo info)
        {
            object[] attribs = info.GetCustomAttributes(typeof(WireInfoAttribute), false);
            int len = attribs.Length;

            Debug.Assert(len == 0 || len == 1);

            if (len == 1)
            {
                return (WireInfoAttribute)attribs[0];
            }
            else
            {
                return WireInfoAttribute.None;
            }
        }

        // How much to indent nested object and array members when converting to a string
        private const int C_INDENT = 2;

        //
        // Provide a formatted ToString method so that we can get good debug output in exceptions/events/logs
        //  this method uses reflection, and will be SLOW! Only use in exceptional cases, not in
        //  high performance codepaths.
        //
        public virtual string ToString(int indent)
        {
            Type type = GetType();
            WireTypeInfo index = GetWireTypeInfo();

            StringBuilder str = new StringBuilder();
            str.Append(type.Name + " {\n");

            for (int i = 0; i < index.fields.Length; i++)
            {
                FieldInfo       field = index.fields[i];
                object          o = field.GetValue(this);

                if ((o != null) && (index.fIsArray[i]) && (index.fieldType[i] != TypeData.TD_STRING) && (index.fieldType[i] != TypeData.TD_BYTE_ARRAY))
                {
                    int actualArraySize = (o as Array).Length;

                    str.Append("".PadLeft(indent + C_INDENT) + field.Name + " is an array of length " + actualArraySize + "\n");

                    for (int j = 0; j < actualArraySize; j++)
                    {
                        object val = (o as Array).GetValue(j);

                        str.Append("".PadLeft(indent + C_INDENT) + field.Name + "[" + j + "]");

                        // Check for array of complex type
                        if (index.fieldType[i] == TypeData.TD_WIREDATA)
                        {
                            str.Append("=" + (val as WireData).ToString(indent + C_INDENT) + "\n");
                        }
                        else
                        {
                            str.Append("=" + PrintValue(val, index.fieldType[i], index.wireInfo[i].HexString, index.wireInfo[i].LimitString, index.wireInfo[i].MaskString) + "\n");
                        }
                    }
                }
                else
                {
                    str.Append("".PadLeft(indent + C_INDENT) + field.Name);

                    if (o == null)
                    {
                        str.Append("= null\n");
                    }
                    // Check for complex type
                    else if (index.fieldType[i] == TypeData.TD_WIREDATA)
                    {
                        str.Append("=" + (o as WireData).ToString(indent + C_INDENT) + "\n");
                    }
                    else
                    {
                        str.Append("=" + PrintValue(o, index.fieldType[i], index.wireInfo[i].HexString, index.wireInfo[i].LimitString, index.wireInfo[i].MaskString) + "\n");
                    }
                }
            }

            str.Append("".PadLeft(indent) + "}");

            return str.ToString();
        }

        // Format a byte array as a hex string
        static protected string ByteArrayToString(byte[] bin)
        {
            StringBuilder str = new StringBuilder(bin.Length * 2 + 1);
            for(int i=0; i < bin.Length; i++)
            {
                str.Append(bin[i].ToString("x2"));
            }

            return str.ToString();
        }


        //
        // Override the ToString method so that we can get good debug output in exceptions/events/logs
        //  this method uses reflection, and will be SLOW! Only use in exceptional cases, not in
        //  high performance codepaths.
        //
        public override string ToString()
        {
            return ToString(0);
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


        //
        // Read a bunch of bytes into a WireData object
        //
        public WireData ReadBytes(byte[] bytes)
        {
            return ReadStream(new MemoryStream(bytes));
        }

        //
        // Read a stream into a WireData object
        //
        public virtual WireData ReadStream(Stream stream)
        {
            // Create the reader, uses UTF8 decoding by default
            return ReadStream(new BinaryReader(stream));
        }

        //
        // Read from a BinaryReader into a WireData object
        //  Strings are decoded with UTF8.
        //  DateTime is converted from a 64 bit systime and is represented in LocalTime
        //
        public virtual WireData ReadStream(BinaryReader binaryReader)
        {
            WireTypeInfo index = GetWireTypeInfo();

            // Log the input buffer
            Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, "WireData Binary Input:");
            Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, LogBinary(binaryReader.BaseStream));

            for (int i = 0; i < index.fields.Length; i++)
            {
                FieldInfo    field = index.fields[i];

                object       o = null;

                if (index.wireInfo[i].Serialize == false ||
                        this.SchemaVersion < index.wireInfo[i].MinSchemaVersionVal ||
                        this.SchemaVersion > index.wireInfo[i].MaxSchemaVersionVal)
                {
                    continue;
                }

                try
                {
                    // Handle arrays
                    if (index.fIsArray[i])
                    {
                        int size = index.wireInfo[i].ArraySize;

                        if (size == -1)
                        {
                            try
                            {
                                size = Convert.ToInt32(index.fields[index.forward[i]].GetValue(this));
                            }
                            catch(InvalidCastException e)
                            {
                                throw new Exception("Field \"" + field.Name + "\" is not an index (numeric) type.", e);
                            }
                        }

                        if (field.FieldType == typeof(string))
                        {
                            string s = new UTF8Encoding().GetString(binaryReader.ReadBytes(size));
                            int termPos = s.IndexOf((char)0);

                            if (termPos > 0)
                            {
                                o = s.Substring(0, s.IndexOf((char)0));
                            }
                            else if (termPos == -1)
                            {
                                o = s;
                            }
                            else
                            {
                                o = "";
                            }
                        }
                        else if(index.fieldType[i] == TypeData.TD_BYTE_ARRAY)
                        {
                            o = binaryReader.ReadBytes(size);
                            // bugs 24888, 31444
                            // Win2k SP2 doesn't throw if size bytes can't be read, it just quietly ignores it..
                            if (((byte[])o).Length < size)
                            {
                                throw new EndOfStreamException("Unable to read " + size + " bytes from stream; only found " + ((byte[])o).Length);
                            }
                        }
                        else
                        {
                            Type[] types = {typeof(int)};
                            object[] param = {size};

                            o = field.FieldType.GetConstructor(types).Invoke(param);

                            for (int j = 0; j < size; j++)
                            {
                                (o as Array).SetValue(ReadValue(binaryReader, index.fieldType[i], field.FieldType.GetElementType(), null), j);
                            }
                        }
                    }
                    else
                    {
                        // For nested WireData objects, default constructors may have already initialized child objects
                        //  with valid state. An example of this is Presence protocol structures that set up a container
                        //  reference to the parent object at construction. In these cases, we want to just use the
                        //  already created object and fill in the values rather than constructing a new one.
                        if (index.fieldType[i] == TypeData.TD_WIREDATA)
                        {
                            o = field.GetValue(this);
                        }

                        o = ReadValue(binaryReader, index.fieldType[i], field.FieldType, o);

                        // check max/min range
                        CheckRange(o, index.wireInfo[i], index.fieldType[i], field.Name);
                    }
                }
                catch (EndOfStreamException e)
                {
                    throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.WIREDATA_END_OF_STREAM, "Reached end of stream trying to read " + field.Name, e);
                }


                field.SetValue(this, o);
            }

            // Log text representation
            Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, "WireData Text Input: ");
            Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, LogText());

            return this;
        }

        private void CheckRange(object o, WireInfoAttribute wireInfo, TypeData typeData, string name)
        {
            long val;

            switch (typeData)
            {
            case TypeData.TD_BYTE:
                val = (long)(byte)o;
                break;

            case TypeData.TD_SHORT:
                val = (long)(short)o;
                break;

            case TypeData.TD_INT:
                val = (long)(int)o;
                break;

            case TypeData.TD_LONG:
                val = (long)(long)o;
                break;

            case TypeData.TD_SBYTE:
                val = (long)(sbyte)o;
                break;

            case TypeData.TD_FLOAT:
                val = (long)(float)o;
                break;

            case TypeData.TD_USHORT:
                val = (long)(ushort)o;
                break;

            case TypeData.TD_UINT:
                val = (long)(uint)o;
                break;

            case TypeData.TD_ULONG:
                val = (long)(ulong)o;
                break;

            default:
                // numeric type, nothing to do
                return;
            }


            if (wireInfo.MaxSet == true && val > wireInfo.Max)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MC_BAD_PARAMETER,
                    "The value specified for field "  + name + " (" + val + ") exceeds the Max allowed value (" + wireInfo.Max + ") !");
            }

            if (wireInfo.MinSet == true && val < wireInfo.Min)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.MC_BAD_PARAMETER_1,
                    "The value specified for field "  + name + " (" +  val + ") is less than the Min allowed value (" + wireInfo.Min + ") !");
            }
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
        // Write a WireData object to the given stream
        //
        public virtual void WriteStream(Stream stream)
        {
            // Create the writer, uses UTF8 encoding by default
            WriteStream(new BinaryWriter(stream));
        }


        //
        // Write a WireData object to the given binaryWriter
        //  Strings are encoded with UTF8.
        //  DateTime is converted to a 64 bit systime in UTC
        //
        public virtual void WriteStream(BinaryWriter binaryWriter)
        {
            WireTypeInfo index = GetWireTypeInfo();

            // Log text representation
            Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, "WireData Text Output: ");
            Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_NORMAL, LogText());

            for (int i = 0; i < index.fields.Length; i++)
            {
                FieldInfo field = index.fields[i];

                if (index.wireInfo[i].Serialize == false ||
                        this.SchemaVersion < index.wireInfo[i].MinSchemaVersionVal ||
                        this.SchemaVersion > index.wireInfo[i].MaxSchemaVersionVal)
                {
                    continue;
                }

                if (WireData.DumpDiagnosticInfo)
                {
                    Xom.Trace(XomAreaName.WireDataTxt, LogLevel.L_HIGH, field.Name);
                }

                object o = field.GetValue(this);

                if (index.fIsArray[i])
                {
                    int actualArraySize = 0;

                    // Define edge case where wiredata would serialize different value with null vs. empty string. Define output
                    // to match the empty string path.
                    if (o == null && index.wireInfo[i].NullTerminate && index.wireInfo[i].ArraySize != -1)
                    {
                        o = String.Empty;
                    }

                    if (o != null)
                    {
                        actualArraySize = index.fieldType[i] == TypeData.TD_STRING ? Encoding.UTF8.GetByteCount((string)o) : (o as Array).Length;

                        if (!ManualArraySize)
                        {
                            // The size of the array or string should not be greater than the ArraySize attribute
                            if (index.wireInfo[i].ArraySize != -1 && actualArraySize > index.wireInfo[i].ArraySize)
                            {
                                throw new Exception("Field \"" + field.Name + "\" contains too many items for it's ArraySize.");
                            }
                        }

                        if (index.fieldType[i] == TypeData.TD_STRING)
                        {
                            byte[] b = new UTF8Encoding().GetBytes((string)o);

                            //
                            // In .Net 2.0, attempting to write a 0 byte
                            // array to the HttpResponse stream results
                            // in an ArgumentOutOfRangeException thrown.
                            // As a result, a WireData object with an empty
                            // string as a member would fail to be written.
                            //
                            if ( b.Length > 0 )
                            {
                                binaryWriter.Write(b);
                            }

                            if( index.wireInfo[i].NullTerminate )
                            {
                                binaryWriter.Write( (byte)0 ); // Write out the null if requested
                            }
                        }
                        else if(index.fieldType[i] == TypeData.TD_BYTE_ARRAY)
                        {
                            byte[] b = (byte[]) o;
                            //
                            // In .Net 2.0, attempting to write a 0 byte
                            // array to the HttpResponse stream results
                            // in an ArgumentOutOfRangeException thrown.
                            // As a result, a WireData object with an empty
                            // byte array as a member would fail to be written.
                            //
                            if ( b.Length > 0 )
                            {
                                binaryWriter.Write(b);
                            }
                        }
                        else
                        {
                            for (int j = 0; j < actualArraySize; j++)
                            {
                                object val = (o as Array).GetValue(j);
                                WriteValue(binaryWriter, val, index.fieldType[i]);
                            }
                        }
                    }

                    if (!ManualArraySize)
                    {
                        // Pad the end of the array/string with 0's if nescessary
                        if ((index.wireInfo[i].ArraySize != -1) && (index.wireInfo[i].ArraySize > actualArraySize))
                        {
                            if (index.fieldType[i] == TypeData.TD_STRING || index.fieldType[i] == TypeData.TD_BYTE_ARRAY)
                            {
                                // this must be a string so ArraySize is in bytes
                                binaryWriter.Write(new byte[index.wireInfo[i].ArraySize - actualArraySize]);
                            }
                            else
                            {
                                if (index.fieldType[i] == TypeData.TD_WIREDATA)
                                {
                                    throw new Exception("WireData(): for type " + GetType().Name + "." + field.FieldType.GetElementType().Name + " -- The number of elements in the array must equal the ArraySize. No padding can be done for complex types.");
                                }
                                else
                                {
                                    for (int j = actualArraySize; j < index.wireInfo[i].ArraySize; j++)
                                    {
                                        WriteValue(binaryWriter, 0, index.fieldType[i]);
                                    }
                                }
                            }
                        }
                    }
                }
                else
                {
                    if (index.reverse[i] != -1)
                    {
                        if (!ManualArraySize)
                        {
                            int iArray = index.reverse[i];

                            object oT = index.fields[iArray].GetValue(this);
                            if (oT == null)
                            {
                                o = 0;
                            }
                            else if (index.fieldType[iArray] == TypeData.TD_STRING)
                            {
                                int iSize = Encoding.UTF8.GetByteCount((string)oT);
                                if( index.wireInfo[iArray].NullTerminate )
                                {
                                    iSize += 1; // Add the null onto the size
                                }
                                o = iSize;
                            }
                            else
                            {
                                o = ((Array)oT).Length;
                            }
                        }
                    }

                    WriteValue(binaryWriter, o, index.fieldType[i]);
                }
            }

            // Log the binary output
            Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, "WireData Binary Output: ");
            Xom.Trace(XomAreaName.WireDataBin, LogLevel.L_NORMAL, LogBinary(binaryWriter.BaseStream));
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

        #region Read/Write Converters
        //
        // Read a value of the provided type from the binaryReader
        //
        private object ReadValue(BinaryReader reader, TypeData typeData, Type type, object o)
        {
            switch (typeData)
            {
            case TypeData.TD_BOOLEAN:
                o = reader.ReadBoolean();
                break;

            case TypeData.TD_BYTE:
                o = reader.ReadByte();
                break;

            case TypeData.TD_CHAR:
                o = reader.ReadChar();
                break;

            case TypeData.TD_DECIMAL:
                o = reader.ReadDecimal();
                break;

            case TypeData.TD_DOUBLE:
                o = reader.ReadDouble();
                break;

            case TypeData.TD_SHORT:
                o = reader.ReadInt16();
                break;

            case TypeData.TD_INT:
                o = reader.ReadInt32();
                break;

            case TypeData.TD_LONG:
                o = reader.ReadInt64();
                break;

            case TypeData.TD_SBYTE:
                o = reader.ReadSByte();
                break;

            case TypeData.TD_FLOAT:
                o = reader.ReadSingle();
                break;

            case TypeData.TD_USHORT:
                o = reader.ReadUInt16();
                break;

            case TypeData.TD_UINT:
                o = reader.ReadUInt32();
                break;

            case TypeData.TD_ULONG:
                o = reader.ReadUInt64();
                break;

            case TypeData.TD_DATETIME:
                o = DateTime.FromFileTimeUtc(reader.ReadInt64());
                break;

            case TypeData.TD_WIREDATA:
                Debug.Assert(type.IsSubclassOf(typeof(WireData)));
                if (o == null)
                {
                    ConstructorInfo ci = type.GetConstructor(Type.EmptyTypes);
                    if (ci == null)
                    {
                        throw new Exception(String.Format("Type {0} must have a public default (parameterless) constructor.", type.ToString()));
                    }
                    else
                    {
                        o = ci.Invoke(null);
                    }
                }

                WireData wd = (WireData)o;
                wd.SchemaVersion = this.SchemaVersion;
                o = wd.ReadStream(reader) ?? o;
                break;

            case TypeData.TD_GUID:
                o = new Guid(reader.ReadBytes(16));
                break;

            default:
                throw new Exception("Type \"" + type.ToString() + "\" not supported.");

            }

            return o;
        }

        //
        // Write a value of the provided type to the binaryWriter
        //
        private void WriteValue(BinaryWriter writer, object o, TypeData typeData)
        {
            switch (typeData)
            {
            case TypeData.TD_BOOLEAN:
                writer.Write(Convert.ToBoolean(o));
                break;

            case TypeData.TD_BYTE:
                writer.Write(Convert.ToByte(o));
                break;

            case TypeData.TD_CHAR:
                writer.Write(Convert.ToChar(o));
                break;

            case TypeData.TD_DECIMAL:
                writer.Write(Convert.ToDecimal(o));
                break;

            case TypeData.TD_DOUBLE:
                writer.Write(Convert.ToDouble(o));
                break;

            case TypeData.TD_SHORT:
                writer.Write(Convert.ToInt16(o));
                break;

            case TypeData.TD_INT:
                writer.Write(Convert.ToInt32(o));
                break;

            case TypeData.TD_LONG:
                writer.Write(Convert.ToInt64(o));
                break;

            case TypeData.TD_SBYTE:
                writer.Write(Convert.ToSByte(o));
                break;

            case TypeData.TD_FLOAT:
                writer.Write(Convert.ToSingle(o));
                break;

            case TypeData.TD_USHORT:
                writer.Write(Convert.ToUInt16(o));
                break;

            case TypeData.TD_UINT:
                writer.Write(Convert.ToUInt32(o));
                break;

            case TypeData.TD_ULONG:
                writer.Write(Convert.ToUInt64(o));
                break;

            case TypeData.TD_DATETIME:
                writer.Write(Convert.ToDateTime(o).ToFileTimeUtc());
                break;

            case TypeData.TD_WIREDATA:
                WireData wd = (WireData)o;
                wd.SchemaVersion = this.SchemaVersion;
                wd.WriteStream(writer);
                break;

            case TypeData.TD_GUID:
                writer.Write(((Guid)o).ToByteArray());
                break;

            default:
                throw new Exception("Type \"" + o.GetType().ToString() + "\" not supported.");

            }
        }

        public void SerializeArray(WireData [] arrObject, int nLength, BinaryWriter binaryWriter)
        {
             for (int i=0;i<nLength;i++)
             {
                arrObject[i].SchemaVersion = this.SchemaVersion;
                arrObject[i].WriteStream(binaryWriter);
             }
        }

        //
        // Write a value of the provided type to a string
        //
        private string PrintValue(object o, TypeData typeData, bool fHex, bool fLimit, bool fMask)
        {
            string str;

            switch (typeData)
            {
            case TypeData.TD_BOOLEAN:
                str = (Convert.ToBoolean(o)).ToString();
                break;

            case TypeData.TD_BYTE:
                str = fHex ? "0x" + (Convert.ToByte(o)).ToString("X2") : (Convert.ToByte(o)).ToString();
                break;

            case TypeData.TD_BYTE_ARRAY:
                str = ByteArrayToString((byte[])o);
                break;

            case TypeData.TD_CHAR:
                str = (Convert.ToChar(o)).ToString();
                break;

            case TypeData.TD_DECIMAL:
                str = (Convert.ToDecimal(o)).ToString();
                break;

            case TypeData.TD_DOUBLE:
                str = (Convert.ToDouble(o)).ToString();
                break;

            case TypeData.TD_SHORT:
                str = fHex ? "0x" + (Convert.ToInt16(o)).ToString("X4") : (Convert.ToInt16(o)).ToString();
                break;

            case TypeData.TD_INT:
                str = fHex ? "0x" + (Convert.ToInt32(o)).ToString("X8") : (Convert.ToInt32(o)).ToString();
                break;

            case TypeData.TD_LONG:
                str = fHex ? "0x" + (Convert.ToInt64(o)).ToString("X16") : (Convert.ToInt64(o)).ToString();
                break;

            case TypeData.TD_SBYTE:
                str = (Convert.ToSByte(o)).ToString();
                break;

            case TypeData.TD_FLOAT:
                str = (Convert.ToSingle(o)).ToString();
                break;

            case TypeData.TD_USHORT:
                str = fHex ? "0x" + (Convert.ToUInt16(o)).ToString("X4") : (Convert.ToUInt16(o)).ToString();
                break;

            case TypeData.TD_UINT:
                str = fHex ? "0x" + (Convert.ToUInt32(o)).ToString("X8") : (Convert.ToUInt32(o)).ToString();
                break;

            case TypeData.TD_ULONG:
                str = fHex ? "0x" + (Convert.ToUInt64(o)).ToString("X16") : (Convert.ToUInt64(o)).ToString();
                break;

            case TypeData.TD_DATETIME:
                str = (Convert.ToDateTime(o).ToFileTimeUtc()).ToString();
                break;

            case TypeData.TD_STRING:
                str = (string)o;
                break;

            case TypeData.TD_GUID:
                str = ((Guid)o).ToString();
                break;

            default:
                throw new Exception("Type \"" + o.GetType().ToString() + "\" not supported.");

            }

            // If the field is masked, replace all of the characters with an
            // asterisk ('*').  This will likely only be used for fields which
            // contain credit card or direct debit account numbers or other
            // equally sensitive data.
            if ( fMask && !String.IsNullOrEmpty(str) )
            {
                str = String.Empty.PadRight(str.Length, '*');
            }

            if (fLimit)
            {
                int length = Config.GetIntSetting("wiredata_stringLimit");

                if (length > 0)
                {
                    if (str.Length > length)
                    {
                        str = str.Substring(0, length) + " (more ...)";
                    }
                }
            }

            return str;
        }

        //
        // Return the size for a given type (only supports types used by ReadValue)
        //
        private uint SizeOfType(TypeData typeData)
        {
            switch (typeData)
            {
            case TypeData.TD_DECIMAL:
            case TypeData.TD_GUID:
                return 16;

            case TypeData.TD_DATETIME:
            case TypeData.TD_DOUBLE:
            case TypeData.TD_LONG:
            case TypeData.TD_ULONG:
                return 8;

            case TypeData.TD_FLOAT:
            case TypeData.TD_INT:
            case TypeData.TD_UINT:
                return 4;

            case TypeData.TD_SHORT:
            case TypeData.TD_USHORT:
                return 2;

            case TypeData.TD_BOOLEAN:
            case TypeData.TD_BYTE:
            case TypeData.TD_CHAR:
            case TypeData.TD_SBYTE:
                return 1;

            case TypeData.TD_WIREDATA:
                return 0;

            default:
                throw new Exception("Type \"" + typeData.ToString() + "\" not supported by SizeOfType.");
            }
        }

        public static uint GetSchemaVersion(HttpRequest req)
        {
            // Assume version 1.0 for back compat
            uint schemaVersion = MakeSchemaVersion(1,0);

            String schemaVersionStr = req.Headers["X-Schema-Ver"];
            if (schemaVersionStr != null)
            {
                schemaVersion = WireInfoAttribute.StringToVersion(schemaVersionStr);
            }

            return schemaVersion;
        }

        public void ValidateSchemaVersion()
        {
            // Check current SchemaVersion against the one the Class expects
            WireTypeInfo myInfo = GetWireTypeInfo();

            if( this.SchemaVersion < myInfo.myWireInfo.MinSchemaVersionVal ||
                this.SchemaVersion > myInfo.myWireInfo.MaxSchemaVersionVal)
            {
                throw new XRLException(HResult.XONLINE_E_UNSUPPORTED_METHOD, XEvent.Id.COMMON_HACK_81,
                    "Wiredata Request SchemaVersion " + WireInfoAttribute.VersionToString(this.SchemaVersion) + " not allowed: " + this.GetType().ToString());
            }
        }

        #endregion
    }
}
