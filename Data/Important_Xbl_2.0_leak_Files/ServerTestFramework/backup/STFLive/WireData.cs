using System;
using System.Reflection;
using System.Net;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.ComponentModel;
using System.Runtime.InteropServices;

using xcs=xonline.common.service;
using xonline.core.wiredata;

namespace ServerTestFramework
{
    //TODO: this should be in a shared place instead of both here AND livelib, but for now it exists in 2 places and needs to be updated accordingly
    public static class WireDataPublicKey
    {
        private static byte[] key = null;
        private static int version = 0;

        public static byte[] GetLatestKey()
        {
            if (key == null)
            {
                UpdateCachedKey();
            }
            return key;
        }

        public static int GetLatestKeyVersion()
        {
            if (version == 0)
            {
                UpdateCachedKeyVersion();
            }
            return version;
        }

        private static void UpdateCachedKey()
        {
            ServerTestFramework.Database.Npdb npdb = new ServerTestFramework.Database.Npdb();
            npdb.ConnectToServer();
            System.Data.SqlClient.SqlDataReader dr;
            string query = @"select [vc_value] from [t_live_registry_settings] 
                            where vc_setting = 'WiredataPublicKey' and
                            vc_environment = '" + ServerTestFramework.Global.XEnv.GetEnv() + "'";
            npdb.ReadData(query, out dr);
            if (dr.HasRows)
            {
                dr.Read();
                string storedKey = dr.GetString(0);
                key = System.Convert.FromBase64String(storedKey);
            }
            else
            {
                throw new Exception(string.Format("Failed to find WiredataPublicKey in t_live_registry_settings for environment: {0}!", ServerTestFramework.Global.XEnv.GetEnv()));
            }
        }

        private static void UpdateCachedKeyVersion()
        {
            ServerTestFramework.Database.Npdb npdb = new ServerTestFramework.Database.Npdb();
            npdb.ConnectToServer();
            System.Data.SqlClient.SqlDataReader dr;
            string query = @"select [vc_value] from [t_live_registry_settings] 
                            where vc_setting = 'WiredataKeyVersion' and
                            vc_environment = '" + ServerTestFramework.Global.XEnv.GetEnv() + "'";
            npdb.ReadData(query, out dr);
            if (dr.HasRows)
            {
                dr.Read();
                string sVersion = dr.GetString(0);
                version = Int32.Parse(sVersion);
            }
            else
            {
                throw new Exception(string.Format("Failed to find WiredataKeyVersion in t_live_registry_settings for environment: {0}!", ServerTestFramework.Global.XEnv.GetEnv()));
            }
        }
    }
    
    /// <summary>
    /// Extend this if you want to include a base class's members in the Wiredata serialization. This will
    /// include all public instance variables in base classes, up through the chain to the base Wiredata class.
    /// Fields in base classes will be serialized first.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public class WireDataIncludeBase : WireData
    {
        // Remove the BindingFlags.DeclaredOnly so that we include inherited members as well
        public WireDataIncludeBase() : base(BindingFlags.Public | BindingFlags.Instance)
        {
        }
    }


    /// <summary>
    /// Provides easy serialization of  structured data into byte streams.
    /// </summary>
    /// <remarks>
    /// The <c>WireData</c> class provides a method of serializing class data into byte streams.  This is especially
    /// useful transfering data over the network.  Using <c>WireData</c> is very simple.  First create a class that derives
    /// from <c>WireData</c>.  Then add public member variables that specify the format of the data that this class targets in
    /// the order it appears in the stream.  For many cases this is enough to start serializing and deserializing with
    /// your <c>WireData</c> class.
    /// <list type="bullet">
    /// <item>
    /// <term>Serialization to a byte[]</term>
    /// <description>Fill out your structure and cast your class to a <c>byte[]</c>.  The resulting <c>byte[]</c> will be your serialization data.  Alternatively you can call WriteStream and pass a <c>Stream</c> for a similar effect.</description>
    /// </item>
    /// <item>
    /// <term>Deserialization from a byte[] or a Stream</term>
    /// <description>Construct a new instance of your class and call ReadStream on your <c>byte[]</c> or <c>Stream</c>.  Your instance will contain the data that was present in the <c>Stream</c>.</description>
    /// </item>
    /// </list>
    ///
    /// WireData derived classes are made up of different data types.  The valid data types for serialization are as follows:
    /// <list type="bullet">
    /// <item>
    /// <term>Supported native types</term>
    /// <description>The types that may make up WireData types are: <c>bool</c>, <c>byte</c>, <c>char</c>, <c>decimal</c>, <c>double</c>, <c>short</c>, <c>int</c>, <c>long</c>, <c>sbyte</c>, <c>float</c>, <c>ushort</c>, <c>uint</c>, <c>ulong</c>, <c>DateTime</c>, <c>string</c>, arrays of any of these types and other <c>WireData</c> derived classes.  <c>DateTime</c> is supported like a native type and is serialized by calling its ToFileTime.</description>
    /// </item>
    /// <item>
    /// <term>Embedded WireData classes</term>
    /// <description><c>WireData</c> classes can also contain other embedded <c>WireData</c> classes as members.</description>
    /// </item>
    /// <item>
    /// <term>Arrays</term>
    /// <description><c>WireData</c> supports arrays of any of the other types of supported data types.  To use an array you must specifiy how many items are in the array.  See <see cref="ServerTestFramework.WireInfoAttribute"/> and "Arrays" section below for details on how to use arrays.</description>
    /// </item>
    /// <item>
    /// <term>Strings</term>
    /// <description>Strings are treated almost identically to arrays.  To use a string you must specifiy how many characters are in the string.  See <see cref="ServerTestFramework.WireInfoAttribute"/> and the "Arrays" section below for more information.  They are UTF8 encoded for serialization.</description>
    /// </item>
    /// </list>
    ///
    /// <b>Arrays</b><br/>
    /// <para>Since Arrays are not always the same size there are special considerations that are nescessary.  For example, a deserializer needs to know how many elements to allocate for the array and how much data to pull in.  A seriailzer needs to know where to serialize the element count for a variable sized array.  For these and other reasons, a <see cref="ServerTestFramework.WireInfoAttribute"/> needs to be specified any time an array is declared.</para>
    /// The size needs to be specified in one of three ways:
    /// <list type="number">
    /// <item>
    /// <term>ArraySize</term>
    /// <description>Specify an <c>ArraySize</c> when the array always has a constant number of elements.  If there are 4 <c>int</c>s (comprising 16 bytes) set <c>SizeParam = 4</c>.  On serialization if the array doesn't have enough elements the stream will be zero-padded.</description>
    /// </item>
    /// <item>
    /// <term>SizeParam</term>
    /// <description>For variable-sized arrays you can tell <c>WireData</c> to look at a different integral (such as <c>int</c>) field to get and set the number of array elements from and to.  Set <c>SizeParam</c> to be the name of the field that represents the element count.  If you set this up then when serializing/deserializing, <c>WireData</c> will take care of setting the linked count so you do not have to.  See the example below for more information.</description>
    /// </item>
    /// <item>
    /// <term>&lt;field&gt;Len</term>
    /// <description>For coveniance you don't usually have to specify the attribute for variable sized arrays at all.  Just take the field that you want to link as if you were using <c>SizeParam</c> above and name it the same as the array but append "Len" to the end.  See the example below for more information.</description>
    /// </item>
    /// </list>
    /// <para><b>Overloaded ReadStream/WriteStream</b></para>
    /// <para>There are situations where the above features don't make up enough functionality to match your protocol.  In these cases you will need to override <c>ReadStream</c> and <c>WriteStream</c> in your <c>WireData</c> derived class.  See <see cref="ServerTestFramework.WireData.ReadStream(Stream)"/> for more information.</para>
    /// </remarks>
    ///
    /// <example>
    /// This sample shows how to call use the main features of WireData.
    /// <code>
    ///    public class ExampleWireData : WireData
    ///    {
    ///        public byte JustAByte = 0;
    ///        [WireInfo(ArraySize=10)] public string ConstString;
    ///        public int SizeForVarString;
    ///        [WireInfo(SizeParam="SizeForVarString")] public string VarString;
    ///        public uint VarByteArrayLen;
    ///        public int[] VarByteArray;
    ///
    ///        [STAThread]
    ///        static void Main(string[] args)
    ///        {
    ///            // Create and fill out the ExampleWireData structure
    ///            ExampleWireData wd1 = new ExampleWireData();
    ///            wd1.JustAByte = 4;
    ///            wd1.ConstString = "hello";
    ///            wd1.VarString = "goodbye";
    ///            wd1.VarByteArray = new int[3] {5, 6, 7};
    ///
    ///            // Serialize ExampleWireData to byte array
    ///            byte[] data = (byte[])wd1;
    ///            Debug.Assert(data.Length == 38);
    ///
    ///            // Create, deserialize and verify that it was converted correctly
    ///            ExampleWireData wd2 = new ExampleWireData();
    ///            wd2.ReadBytes(data);
    ///            Debug.Assert(wd2.JustAByte == 4);
    ///            Debug.Assert(wd2.ConstString == "hello");
    ///            Debug.Assert(wd2.VarString == "goodbye");
    ///            Debug.Assert(wd2.VarByteArray[0] == 5);
    ///            Debug.Assert(wd2.VarByteArray[1] == 6);
    ///            Debug.Assert(wd2.VarByteArray[2] == 7);
    ///        }
    ///    }
    /// </code>
    /// </example>
    ///
    [StructLayout(LayoutKind.Sequential)]
    public class WireData
    {
        [WireInfo(Serialize=false)]
        protected static UTF8Encoding    utf8 = new UTF8Encoding();
        [WireInfo(Serialize=false)]
        protected static UnicodeEncoding unicodeEnc = new UnicodeEncoding();

        public static uint MakeSchemaVersion(ushort major, ushort minor)
        {
            return (uint)major << 16 | (uint)minor;
        }

        // Fuzzing flag. If true, the data will be fuzzed if it has the [FuzzData()]
        // attribute. If false, all fuzzing will be skipped.
        [WireInfo(Serialize = false)]
        public static bool Fuzz = false;

        // This is the version number of the latest schema. Must be the same as
        // XLIVE_SCHEMA_VERSION in xonline.xd in the client tree.
        [WireInfo(Serialize=false)]
        private static readonly uint CurrentSchemaVersion = MakeSchemaVersion(6, 6);
           
        // Version of the schema to use for serializing/deserializing this object.
        [WireInfo(Serialize=false)]
        public uint SchemaVersion = CurrentSchemaVersion;

        /// <summary>
        /// If set, you will need to manually provide array sizes when writing WireDatas
        /// </summary>
        [WireInfo(Serialize=false)]
        public bool ManualArraySize = false;

        /// <summary>
        /// Setting this to true will dump WireData info as it's being written to a stream
        /// </summary>
        [WireInfo(Serialize=false)]
        public static bool DumpDiagnosticInfo = false;

        /// <summary>
        /// If set, overrides NullTerminated attribute. That is things that are supposed to be
        ///  null terminated, won't be.
        /// </summary>
        [WireInfo(Serialize=false)]
        public bool NullTermOverRide = false;

        private class SizeParamIndex
        {
            public int[] forward = null;
            public int[] reverse = null;

            public SizeParamIndex(int size)
            {
                forward = new int[size];
                reverse = new int[size];

                for (int i = 0; i < size; i++)
                {
                    forward[i] = -1;
                    reverse[i] = -1;
                }
            }
        }

        [WireInfo(Serialize=false)]
        private static Hashtable sizeParamIndicies = new Hashtable();
        [WireInfo(Serialize=false)]
        private static Hashtable fieldCache = new Hashtable();

        [WireInfo(Serialize=false)]
        protected static BindingFlags defaultBindingFlags = (BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        public WireData() : this(defaultBindingFlags)
        {
        }

        protected static void InitFieldCache ( Type type )
        {
            InitFieldCache(type, defaultBindingFlags);
        }

        protected static void InitFieldCache ( Type type, BindingFlags bindingFlags )
        {
            // Check to see if this WireData has already been initialized.
            if (sizeParamIndicies[type] != null)
                return;

            //Regarding the old comment below... the docs indicate otherwise.  Maybe it was ancient .NET v1 problem?
            //I'm adding the pre-check above as the lock was majorly impacting kdc stress perf.

            // Grab the lock to make sure we get this done in the right order.  We would like to do a early out for
            // this in the common case but because of some .NET out of order processing magic, execution might not occur in
            // the expected order.
            // We lock on the hashtable, which is a more restrictive lock than we might be able to use (GetType())
            // might be better but then we have to lock sizeParamIndicies at exactly the right places, which is even
            // more confusing.
            lock (sizeParamIndicies)
            {
                // Check to see if this WireData has already been initialized.
                if (sizeParamIndicies[type] != null)
                    return;

                //if this class is marked as not serializable, don't try to serialize it
                WireDataInfoAttribute []wdClassInfo=(WireDataInfoAttribute[])type.GetCustomAttributes(typeof(WireDataInfoAttribute), true);
                if (wdClassInfo!=null && wdClassInfo.Length!=0 && !wdClassInfo[0].Serialize)
                {
                    sizeParamIndicies.Add(type, new SizeParamIndex(0));
                    fieldCache.Add(type, new FieldCache(new FieldInfo[0], false));
                    return;
                }

                // Index this WireData derivative.
                // If not DeclaredOnly (which means we are including inherited members), then we
                // need to sort by the hierarchy.  Within a given class, the order of fields
                // is correct, but the order of classes is reversed.
                FieldCache fc;
                if ((bindingFlags & BindingFlags.DeclaredOnly) == 0)
                {
                    fc = new FieldCache(type.GetFields(bindingFlags), true);
                    fc.AddForcedFields(type.GetFields(BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic), true);
                }
                else
                {
                    fc = new FieldCache(type.GetFields(bindingFlags), false);
                    fc.AddForcedFields(type.GetFields(BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic | BindingFlags.DeclaredOnly), false);
                }
                SizeParamIndex index = new SizeParamIndex(fc.Fields.Length);

                for (int i = 0; i < fc.Fields.Length; i++)
                {
                    FieldInfo field = fc.Fields[i];
                    WireInfoAttribute wireInfo = fc.WireInfo[i];

                    // ignore if we are not serializing or we were forced to serialize
                    if (!wireInfo.Serialize || wireInfo.ForceSerialize)
                        continue; // ignore this field

                    if (field.FieldType.IsArray || field.FieldType == typeof(string))
                    {
                        if (wireInfo.ArraySize == -1)
                        {
                            if (!wireInfo.WriteOnlyVarLenString)
                            {
                                string sizeParamName = fc.WireInfo[i].SizeParam;
                                if (sizeParamName == null)
                                    sizeParamName = field.Name + "Len";

                                int j;
                                for (j = 0; j < i; j++)
                                    if (fc.Fields[j].Name == sizeParamName)
                                        break;

                                if (j == i)
                                    throw new Exception("Field \"" + field.Name + "\" must have either an ArraySize, a SizeParam or there must be a field named \"" + field.Name + "Len\".");

                                index.forward[i] = j;
                                index.reverse[j] = i;
                            }
                        }
                        else
                        {
                            if (wireInfo.SizeParam != null)
                                throw new Exception("Field \"" + field.Name + "\" can not have both a SizeParam and an ArraySize.");
                        }
                    }
                }
                sizeParamIndicies.Add(type, index);
                fieldCache.Add(type, fc);
            }
        }

        /// <summary>
        /// Gets the static entry in the WireData field cache that
        /// corresponds to the type passed in. If one does not exist,
        /// InitFieldCache will create one.
        /// </summary>
        /// <param name="type">Type to get the field cache line for.</param>
        /// <returns>The FieldCache object for the given type, or null if one cannot be constructed.</returns>
        public static WireData.FieldCache GetFieldCacheLine (Type type)
        {
            try
            {
                if (!fieldCache.Contains(type))
                {
                    WireData.InitFieldCache(type);
                }
            }
            catch (Exception ex)
            {
                Global.RO.Error(ex.Message);
                return null;
            }
            return (WireData.FieldCache) fieldCache[type];
        }

        public WireData(BindingFlags bindingFlags)
        {
            InitFieldCache(this.GetType(), bindingFlags);
        }

        /// <summary>
        /// This serializes a <c>WireData</c> class to a byte[].
        /// </summary>
        public static explicit operator byte[](WireData wiredata)
        {
            if (wiredata == null)
                return null;
            MemoryStream stream = new MemoryStream();
            wiredata.WriteStream(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// ReadBytes deserializes a byte[] to a <c>WireData</c> class.
        /// </summary>
        public WireData ReadBytes(byte[] bytes)
        {
            if (bytes == null)
                return null;
            return ReadStream(new BinaryReader(new MemoryStream(bytes)));
        }

        /// <summary>
        /// ReadBytes deserializes a byte[] to a <c>WireData</c> class.
        /// </summary>
        /// <param name="bytes">Byte array of data, may be larger than necessary</param>
        /// <param name="bytesSize">The number of bytes of data to use. Must be less than or equal to bytes.Length.</param>
        /// <returns></returns>
        public WireData ReadBytes(byte[] bytes, int bytesSize)
        {
            return ReadStream(new BinaryReader(new MemoryStream(bytes, 0, bytesSize)));
        }

        public void ReadDelegate(xonline.common.service.WireData ignored, BinaryReader binaryReader)
        {
            SizeParamIndex index = (SizeParamIndex)sizeParamIndicies[GetType()];
            if (index == null)
                throw new Exception("This WireData type has not been initialized!  It should have been found in the sizeParamIndicies hashtable.");

            FieldCache fc = (FieldCache)fieldCache[GetType()];

            for (int i = 0; i < fc.Fields.Length; i++)
            {
                FieldInfo field = fc.Fields[i];
                WireInfoAttribute wireInfo = fc.WireInfo[i];

                if (!wireInfo.Serialize ||
                        this.SchemaVersion < wireInfo.MinSchemaVersionVal ||
                        this.SchemaVersion > wireInfo.MaxSchemaVersionVal)
                    continue;

                object o = null;
                // Handle arrays
                if (field.FieldType.IsArray || field.FieldType == typeof(string))
                {
                    int size = wireInfo.ArraySize;
                    if (size == -1 && !wireInfo.WriteOnlyVarLenString)
                    {
                        try
                        {
                            size = Convert.ToInt32(fc.Fields[index.forward[i]].GetValue(this));
                        }
                        catch (InvalidCastException e)
                        {
                            throw new Exception("Field \"" + field.Name + "\" is not an index (numeric) type.", e);
                        }
                    }

                    if (field.FieldType == typeof(string))
                    {
                        byte[] rawBytes = ReadBytes(binaryReader, size);

                        string s;
                        if (wireInfo.UnicodeEncoded)
                        {
                            s = unicodeEnc.GetString(rawBytes);
                        }
                        else
                        {
                            s = utf8.GetString(rawBytes);
                        }
                        int termPos = s.IndexOf((char)0);
                        if (termPos > 0)
                            o = s.Substring(0, s.IndexOf((char)0));
                        else if (termPos == -1)
                            o = s;
                        else
                            o = "";
                    }
                    else if (field.FieldType == typeof(byte[]))
                    {
                        o = ReadBytes(binaryReader, size);
                    }
                    else
                    {
                        o = field.GetValue(this);
                        if (o == null)
                        {
                            ArrayList values = new ArrayList();
                            Type elementType = field.FieldType.GetElementType();

                            if (size == -1)
                            {
                                try
                                {
                                    while (true)
                                    {
                                        values.Add(ReadValue(binaryReader, elementType, null));
                                    }
                                }
                                catch (EndOfStreamException)
                                {
                                    // swallow this, for it is the end, which means we will lose the cases where there was a
                                    // partial element.  changing that requires somewhat of a rearchitecting of the reading code
                                }
                            }
                            else
                            {
                                for (int j = 0; j < size; j++)
                                    values.Add(ReadValue(binaryReader, elementType, null));
                            }

                            o = values.ToArray(elementType);
                        }
                        else
                        {
                            // Use type info from the actual data passed in.
                            for (int k = 0; k < (o as Array).Length; ++k)
                            {
                                object val = (o as Array).GetValue(k);
                                (o as Array).SetValue(ReadValue(binaryReader, val.GetType(), val), k);
                            }
                        }
                    }
                }
                else
                {
                    o = ReadValue(binaryReader, field.FieldType, null);
                    CheckRange(o, wireInfo, field.FieldType, field.Name);
                }
                                
                field.SetValue(this, o);
            }
        }

        /// <summary>
        /// Private function for reading a byte[] from the reader.
        /// </summary>
        /// <param name="binaryReader">The reader to read from.</param>
        /// <param name="count">The number of bytes to read. -1 means read to the end.</param>
        /// <returns>A byte[] of the bytes read.</returns>
        private byte[] ReadBytes (BinaryReader binaryReader, int count)
        {
            byte[] ans = null;

            if (count == -1)
            {
                List<byte[]> byteSegments = new List<byte[]>();
                int arbitrarySize = 1 * 1024 * 1024;

                while (true)
                {
                    // read a MB at a time
                    byte[] bytes = binaryReader.ReadBytes(arbitrarySize);

                    // no bytes left to read
                    if (bytes.Length == 0)
                    {
                        break;
                    }

                    byteSegments.Add(bytes);
                }

                if (byteSegments.Count == 0)
                {
                    ans = new byte[0];
                }
                else if (byteSegments.Count == 1)
                {
                    ans = byteSegments[0];
                }
                else
                {
                    // count the total byte length
                    int totalCount = 0;

                    foreach (byte[] bytes in byteSegments)
                    {
                        totalCount += bytes.Length;
                    }

                    // create a new array to hold them all
                    ans = new byte[totalCount];

                    // copy them together
                    totalCount = 0;

                    foreach (byte[] bytes in byteSegments)
                    {
                        Buffer.BlockCopy(bytes, 0, ans, totalCount, bytes.Length);
                        totalCount += bytes.Length;
                    }
                }
            }
            else
            {
                ans = binaryReader.ReadBytes(count);
            }

            return ans;
        }
        
        #region Reader
        /// <summary>
        /// ReadStream deserializes a stream to fill this <c>WireData</c> class.
        /// </summary>
        /// <param name="stream">The source stream to deserialize from.</param>
        /// <returns>Returns a copy of itself.  This is just a convenience for constructing and deserializing at once.</returns>
        /// <example>
        /// <b>Overloaded ReadStream/WriteStream</b>
        /// <para>When implementing a complex protocol you may run into situations where the built in functionality is not sufficient.  An common example of this is when a header precedes a section that's structure depends on a value in the header.  For example, a IP packet has a byte 24 bytes in which if it equals 17 then the rest of the packet after the header should be interpreted as UDP and if it's 6, TCP.  This affects the following structure of the packet.</para>
        /// <para>The example below is a trivialized version of making TCP/UDP/IP packets.  For simplicity I am leaving out portions of the protocol and not actually handling the body of the packets.  This implementation is completely self-contained.  All you have to do is create a <c>Packet</c> object and call ReadStream on it to pull in a UDP or TCP packet.</para>
        /// <code>
        ///    public class Packet : WireData
        ///    {
        ///        public IPHeader IPHeader;
        ///        public ProtocolHeader ProtocolHeader;
        ///
        ///        public override WireData ReadStream(Stream stream)
        ///        {
        ///            IPHeader.ReadStream(stream);
        ///            Debug.Assert(IPHeader.Type == 0x11 || IPHeader.Type == 0x6);
        ///            if (IPHeader.Type == 0x11)
        ///                ProtocolHeader = (ProtocolHeader)new UDPHeader().ReadStream(stream);
        ///            else
        ///                ProtocolHeader = (ProtocolHeader)new TCPHeader().ReadStream(stream);
        ///
        ///            return this;
        ///        }
        ///
        ///        public override void WriteStream(Stream stream)
        ///        {
        ///            if (ProtocolHeader is UDPHeader)
        ///                IPHeader.Type = 0x11;
        ///            else
        ///                IPHeader.Type = 0x6;
        ///
        ///            IPHeader.WriteStream(stream);
        ///            ProtocolHeader.WriteStream(stream);
        ///        }
        ///    }
        ///
        ///    public class IPHeader : WireData
        ///    {
        ///        public byte Version;
        ///        public byte TOS;
        ///        public ushort TotalSize;
        ///        [WireInfo(ArraySize=5)] public byte[] Other1;
        ///        public byte Type;
        ///        [WireInfo(ArraySize=10)] public byte[] Other2;
        ///    }
        ///
        ///    public class ProtocolHeader : WireData
        ///    {
        ///    }
        ///
        ///    public class UDPHeader : ProtocolHeader
        ///    {
        ///        public short SourcePort;
        ///        public short DestPort;
        ///        public short DataLen;
        ///        public short Checksum;
        ///        [WireInfo(ArraySize=0)] public byte[] Data;
        ///    }
        ///
        ///    public class TCPHeader : ProtocolHeader
        ///    {
        ///        public short SourcePort;
        ///        public short DestPort;
        ///        public uint SequenceNumber;
        ///        [WireInfo(ArraySize=12)] public byte[] Other2;
        ///        [WireInfo(ArraySize=0)] public byte[] Data;
        ///    }
        ///    </code>
        /// </example>
        public WireData ReadStream(Stream stream)
            // DO NOT MAKE THIS VIRTUAL! If you need to override it, override ReadStream(BinaryReader) instead - reljam
        {
            // Create the reader, uses UTF8 decoding by default
            return ReadStream(new BinaryReader(stream));
        }

        public virtual WireData ReadStream(BinaryReader binaryReader)
        {
            xonline.common.service.WireDataReadDelegate readDelegate = this.ReadDelegate;

            try
            {
                if (EncryptionRequired)
                    //WireDataDecrypt.Read(new xonline.common.service.WireData(), readDelegate, binaryReader);
                    throw new NotSupportedException("You can't decrypt WireData ibjects in test code.");
                else
                {
                    readDelegate(new xonline.common.service.WireData(), binaryReader);
                }
            }
            catch (EndOfStreamException e)
            {
                throw new xcs.XRLException(xcs.HResult.XONLINE_E_END_OF_STREAM, xcs.XEvent.Id.WIREDATA_END_OF_STREAM, 
                    "Failed to read enough bytes for type " + GetType().Name, e);
            }
            return this;
        }
        #endregion

        #region Writer
        /// <summary>
        /// ReadStream serializes this <c>WireData</c> class into a stream.
        /// </summary>
        /// <remarks>
        /// See <see cref="ServerTestFramework.WireData.ReadStream(Stream)"/> for more information and an example.
        /// </remarks>
        /// <param name="stream">The destination stream to serialize to.</param>
        public void WriteStream(Stream stream)
            // DO NOT MAKE THIS VIRTUAL! If you need to override it, override WriteStream(BinaryWriter) instead - reljam
        {
            // Create the writer, uses UTF8 encoding by default
            WriteStream(new BinaryWriter(stream));
        }

        public void WriteDelegate(xonline.common.service.WireData ignored, BinaryWriter binaryWriter)
        {
            SizeParamIndex index = (SizeParamIndex)sizeParamIndicies[GetType()];
            if (index == null)
                throw new Exception("This WireData type has not been initialized!  It should have been found in the sizeParamIndicies hashtable.");

            FieldCache fc = (FieldCache)fieldCache[GetType()];

            for (int i = 0; i < fc.Fields.Length; i++)
            {
                FieldInfo field = fc.Fields[i];
                WireInfoAttribute wireInfo              = fc.WireInfo[i];
                Utilities.FuzzDataAttribute fuzzInfo    = fc.FuzzInfo[i];

                if (!wireInfo.Serialize ||
                            this.SchemaVersion < wireInfo.MinSchemaVersionVal ||
                            this.SchemaVersion > wireInfo.MaxSchemaVersionVal)
                    continue;

                if (WireData.DumpDiagnosticInfo)
                    Console.WriteLine(field.DeclaringType.ToString() + "::" + field.Name);

                object o = field.GetValue(this);

                if (field.FieldType.IsArray || field.FieldType == typeof(string))
                {
                    long startPos = binaryWriter.BaseStream.Position;
                    int actualArraySize = 0;

                    if (o != null)
                    {
                        actualArraySize = field.FieldType.IsArray ? (o as Array).Length : (o as string).Length;

                        if (!ManualArraySize)
                        {
                            // The size of the array or string should not be greater than the ArraySize attribute
                            if (wireInfo.ArraySize != -1 && actualArraySize > wireInfo.ArraySize)
                                throw new Exception("Field \"" + field.Name + "\" contains too many items for it's ArraySize.");
                        }

                        // check for fuzzing, if we should be doing it, we are going to jump
                        if (WireData.Fuzz && fc.FuzzClass && fuzzInfo != null && fuzzInfo.Fuzz)
                        {
                            Utilities.FuzzArrayAttribute faa = fuzzInfo as Utilities.FuzzArrayAttribute;

                            if (faa == null)
                            {
                                throw new Utilities.FuzzDataAttributeException("Attempt to fuzz an array not using a " +
                                    "FuzzArrayAttribute.  This should not be possible, it indicates a bug in the " +
                                    "FuzzDataAttribute.BindType function, or a failure to call it.");
                            }

                            faa.FuzzWriteArray(binaryWriter, o, field,
                                (wireInfo.UnicodeEncoded ? (Encoding) unicodeEnc : (Encoding) utf8),
                                (wireInfo.NullTerminated && !NullTermOverRide), actualArraySize);

                            // at this point we should be done
                            continue;
                        }

                        if (field.FieldType.IsArray)
                        {
                            char[] oChar = o as char[];
                            byte[] oByte = o as byte[];

                            if( wireInfo.UnicodeEncoded &&
                                (actualArraySize > 0) &&
                                (oChar != null) )
                            {
                                byte[] bytes = new byte[ oChar.Length * 2 ];
                                unicodeEnc.GetBytes( oChar, 0, oChar.Length, bytes, 0 );
                                binaryWriter.Write( bytes );

                                if( (wireInfo.NullTerminated) && !NullTermOverRide )
                                {
                                    binaryWriter.Write( (ushort)0 );
                                }
                            }
                            else if (oByte != null)
                            {
                                binaryWriter.Write(oByte);
                            }
                            else
                            {
                                Array oArray = o as Array;

                                for (int j = 0; j < actualArraySize; j++)
                                {
                                    object val = oArray.GetValue(j);
                                    WriteValue(binaryWriter, val);
                                }
                            }
                        }
                        else // This is a string
                        {
                            string s = (string)o;

                            if( wireInfo.UnicodeEncoded )
                            {
                                binaryWriter.Write( unicodeEnc.GetBytes( s ) );
                            }
                            else
                            {
                                binaryWriter.Write( utf8.GetBytes( s ) );
                            }

                            if( (wireInfo.NullTerminated) && !NullTermOverRide )
                            {
                                if( wireInfo.UnicodeEncoded )
                                {
                                    binaryWriter.Write( (ushort)0 );
                                }
                                else
                                {
                                    binaryWriter.Write( (byte)0 );
                                }
                            }
                        }
                    }

                    if (!ManualArraySize)
                    {
                        // Pad the end of the array/string with 0's if nescessary
                        if (wireInfo.ArraySize != -1)
                        {
                            if (field.FieldType.IsArray)
                            {
                                if (field.FieldType.GetElementType().IsSubclassOf(typeof(WireData)))
                                {
                                    ConstructorInfo ci = field.FieldType.GetElementType().GetConstructor(Type.EmptyTypes);
                                    if (ci == null)
                                        throw new Exception("WireData(): for type " + GetType().Name + "::" + field.FieldType.GetElementType().Name + " -- If the number of elements in the array is less than the ArraySize, the class must have a default constructor to use for padding the end of the array with empty structures.");

                                    int size = (ci.Invoke(null) as WireData).Size() * (wireInfo.ArraySize - actualArraySize);

                                    for (int j = 0; j < size; j++)
                                        binaryWriter.Write((byte)0);
                                }
                                else
                                {
                                    for (int j = actualArraySize; j < wireInfo.ArraySize; j++)
                                        WriteValue(binaryWriter, 0, field.FieldType.GetElementType());
                                }
                            }
                            else
                            {
                                // this must be a string so ArraySize is in bytes
                                binaryWriter.Write(new byte[wireInfo.ArraySize - (binaryWriter.BaseStream.Position - startPos)]);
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
                            object oT = fc.Fields[index.reverse[i]].GetValue(this);
                            if (oT == null)
                                o = 0;
                            else
                            {
                                // Determining the size of an array is not as simple as string.Length
                                // we need to convert the string to UTF-8 and get the size of that
                                // it would be great if we could cache this....
                                if (oT is Array)
                                    o = ((Array)oT).Length;
                                else
                                {
                                    if( fc.WireInfo[index.reverse[i]].UnicodeEncoded )
                                    {
                                        if( (fc.WireInfo[index.reverse[i]].NullTerminated) && !NullTermOverRide )
                                            o = unicodeEnc.GetByteCount((string)oT) + 2;
                                        else
                                            o = unicodeEnc.GetByteCount((string)oT);
                                    }
                                    else
                                    {
                                        if( (fc.WireInfo[index.reverse[i]].NullTerminated) && !NullTermOverRide )
                                            o = utf8.GetByteCount((string)oT) + 1;
                                        else
                                            o = utf8.GetByteCount((string)oT);
                                    }
                                }
                            }
                        }
                    }
                    if (wireInfo.OnlySerializeIfNotEmpty && (int) o==0)
                        return;

                    // Check that we should be fuzzing at all
                    if (WireData.Fuzz && fc.FuzzClass && fuzzInfo != null && fuzzInfo.Fuzz)
                    {
                        fuzzInfo.FuzzWrite(binaryWriter, o);
                    }
                    else
                    {
                        WriteValue(binaryWriter, o, field.FieldType);
                    }
                }
            }
        }
        
        public virtual void WriteStream(BinaryWriter binaryWriter)
        {
            xcs.WireDataWriteDelegate writeDelegate = this.WriteDelegate;

            if (this.EncryptionRequired)
            {
                using (xcs.RsaPublicKey key = new xcs.RsaPublicKey(WireDataPublicKey.GetLatestKeyVersion(), WireDataPublicKey.GetLatestKey())) 
               {

                // note that we're passing a new xonline.common.service.WireData object that we don't use, in order to make the function signatures match
                WireDataEncrypt.Write(new xonline.common.service.WireData(), writeDelegate, binaryWriter, key);
               }
            }
            else
            {
                // note that we're passing a new xonline.common.service.WireData object that we don't use, in order to make the function signatures match
                WriteDelegate(new xonline.common.service.WireData(), binaryWriter);
            }
   
        }
        #endregion

        /// <summary>
        /// Returns the size of this WireData class as currently configured.
        /// </summary>
        /// <remarks>
        /// This is expensive because it requires actually serializing the structure and getting the length of the resulting data.
        /// </remarks>
        public virtual int Size()
        {
            MemoryStream stream = new MemoryStream();
            WriteStream(stream);
            return (int)stream.Length;
        }

        #region Read/Write Converters

        private object ReadValue(BinaryReader reader, Type type, object obj)
        {
            if (type == typeof(bool))
                return reader.ReadBoolean();
            else if (type == typeof(byte))
                return reader.ReadByte();
            else if (type == typeof(char))
                return reader.ReadChar();
            else if (type == typeof(decimal))
                return reader.ReadDecimal();
            else if (type == typeof(double))
                return reader.ReadDouble();
            else if (type == typeof(short))
                return reader.ReadInt16();
            else if (type == typeof(int))
                return reader.ReadInt32();
            else if (type == typeof(long))
                return reader.ReadInt64();
            else if (type == typeof(sbyte))
                return reader.ReadSByte();
            else if (type == typeof(float))
                return reader.ReadSingle();
            else if (type == typeof(ushort))
                return reader.ReadUInt16();
            else if (type == typeof(uint))
                return reader.ReadUInt32();
            else if (type == typeof(ulong))
                return reader.ReadUInt64();
            else if (type == typeof(DateTime))
                return DateTime.FromFileTimeUtc(reader.ReadInt64());
            else if (type == typeof(Guid))
                return new Guid(reader.ReadBytes(16));
            else if (type.IsSubclassOf(typeof(WireData)))
            {
                if (obj == null)
                {
                    obj = (type.GetConstructor(Type.EmptyTypes).Invoke(null));
                }

                WireData wd = (WireData)obj;
                wd.SchemaVersion = this.SchemaVersion;
                return wd.ReadStream(reader);
            }
            else
                throw new Exception("Type \"" + type.ToString() + "\" not supported.");
        }

        private void WriteValue (BinaryWriter writer, object o)
        {
            BinaryWriteValue(writer, o, null, this);
        }
        private void WriteValue (BinaryWriter writer, object o, Type type)
        {
            BinaryWriteValue(writer, o, type, this);
        }

        /// <summary>
        /// Writes an object to the writer using the correctly typed function.
        /// </summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="o">The object to write.</param>
        public static void BinaryWriteValue (BinaryWriter writer, object o)
        {
            BinaryWriteValue(writer, o, null, null);
        }

        /// <summary>
        /// Writes an object to the writer using the correctly typed function.
        /// </summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="o">The object to write.</param>
        /// <param name="type">The type to write the object as.</param>
        public static void BinaryWriteValue (BinaryWriter writer, object o, Type type)
        {
            BinaryWriteValue(writer, o, type, null);
        }

        /// <summary>
        /// Writes an object to the writer using the correctly typed function.
        /// </summary>
        /// <param name="writer">The writer to write to.</param>
        /// <param name="o">The object to write.</param>
        /// <param name="type">The type to write the object as.</param>
        /// <param name="wiredata">The WireDate to inherit schema version from.</param>
        private static void BinaryWriteValue (BinaryWriter writer, object o, Type type, WireData wiredata)
        {
            if (type == null)
                type = o.GetType();

            if (type == typeof(bool))
                writer.Write(Convert.ToBoolean(o));
            else if (type == typeof(byte))
                writer.Write(Convert.ToByte(o));
            else if (type == typeof(char))
                writer.Write(Convert.ToChar(o));
            else if (type == typeof(decimal))
                writer.Write(Convert.ToDecimal(o));
            else if (type == typeof(double))
                writer.Write(Convert.ToDouble(o));
            else if (type == typeof(short))
                writer.Write(Convert.ToInt16(o));
            else if (type == typeof(int))
                writer.Write(Convert.ToInt32(o));
            else if (type == typeof(long))
                writer.Write(Convert.ToInt64(o));
            else if (type == typeof(sbyte))
                writer.Write(Convert.ToSByte(o));
            else if (type == typeof(float))
                writer.Write(Convert.ToSingle(o));
            else if (type == typeof(ushort))
                writer.Write(Convert.ToUInt16(o));
            else if (type == typeof(uint))
                writer.Write(Convert.ToUInt32(o));
            else if (type == typeof(ulong))
                writer.Write(Convert.ToUInt64(o));
            else if (type == typeof(DateTime))
                writer.Write(Convert.ToDateTime(o).ToFileTimeUtc());
            else if (type == typeof(Guid))
            {
                Guid g = (Guid) o;
                writer.Write(g.ToByteArray());
            }
            else if (type == typeof(xonline.common.service.Puid))
            {
                xonline.common.service.Puid g = (xonline.common.service.Puid) o;
                writer.Write((ulong)g);
            }
            else if (type.IsSubclassOf(typeof(WireData)))
            {
                if (o != null)  // If the WireData is null then assume a 0 size and don't output anything
                {
                    WireData wd = (WireData)o;
                    if (wiredata != null)
                    {
                        wd.SchemaVersion = wiredata.SchemaVersion;
                    }
                    wd.WriteStream(writer);
                }
            }
            else
                throw new Exception("Type \"" + type.ToString() + "\" not supported.");
        }

        #endregion

        // check max/min range
        private void CheckRange(object o, WireInfoAttribute wireInfo, Type type, string name)
        {
            long val;

            if (!wireInfo.MaxSet && !wireInfo.MinSet)
            {
                return;
            }

            if (type == typeof(byte))
            {
                val = (long)((byte) o);
            }
            else {
                if(type == typeof(decimal))
                {
                    val = (long)((decimal) o);
                }
                else 
                {
                    if(type == typeof(double)) {
                        val = (long)((double) o);
                    }
                    else 
                    {
                        if(type == typeof(short))
                        {   
                            val = (long)((short) o);
                        }
                        else 
                        {
                             if(type == typeof(int))
                             {
                                val = (long)((int) o);
                             }
                             else {
                                  if(type == typeof(long))
                                  {
                                    val = (long)((long) o);
                                  }
                                  else 
                                  {
                                      if(type == typeof(sbyte)){
                                          val = (long)((sbyte) o);
                                      }
                                      else {
                                        if(type == typeof(float)) 
                                        {
                                             val = (long)((float) o);
                                        }
                                        else 
                                        {
                                            if(type == typeof(ushort))
                                            {   
                                                val = (long)((ushort) o);
                                            }
                                            else {
                                                if(type == (typeof(uint)))
                                                {
                                                   val = (long)((uint) o);
                                                }
                                                else
                                                {
                                                    if(type == typeof(ulong)) 
                                                    {
                                                        val = (long)((ulong)o);
                                                    }
                                                    else 
                                                    {
                                                        return;
                                                    }
                                                }
                                            }
                                        }
                                      }
                                  }                                                             
                             }
                        }
                    }
                }
            }
 

            if (wireInfo.MaxSet == true && val > wireInfo.Max)
            {
                throw new Exception("The value specified for field " + name + " (" + val + ") exceeds the Max allowed value (" + wireInfo.Max + ") !");
            }

            if (wireInfo.MinSet == true && val < wireInfo.Min)
            {
                throw new Exception("The value specified for field " + name + " (" + val + ") is less than the Min allowed value (" + wireInfo.Min + ") !");
            }
        }

        // Returns the field cache that containes information on all the fields and the
        // related / important attributes.
        public static Hashtable GetFieldCache ()
        {
            return fieldCache;
        }

        public class FieldCache
        {
            public FieldInfo[] Fields;
            public WireInfoAttribute[] WireInfo;
            public Utilities.FuzzDataAttribute[] FuzzInfo;
            public bool FuzzClass;

            public FieldCache(FieldInfo[] fields, bool bSortedByClass)
            {
                if (bSortedByClass)
                {
                    this.Fields = SortFields(fields);
                }
                else
                {
                    this.Fields = fields;
                }

                WireInfo = new WireInfoAttribute[this.Fields.Length];
                FuzzInfo = new Utilities.FuzzDataAttribute[this.Fields.Length];
                for (int i = 0; i < this.Fields.Length; i++)
                {
                    WireInfo[i] = GetWireInfo(this.Fields[i]);
                    FuzzInfo[i] = GetFuzzInfo(this.Fields[i]);
                }

                FuzzClass = false;
            }

            /// <summary>
            /// Adds the fields that have WireData.ForceSerialize set to true.
            /// </summary>
            /// <param name="fields">The fields to check.</param>
            /// <param name="bSortedByClass">True to sort the fields, false if not.</param>
            public void AddForcedFields (FieldInfo[] fields, bool bSortedByClass)
            {
                // we'll use this to short-circuit if no forced fields found
                bool parity_safety = true;

                LinkedList<FieldInfo> ll_fields =
                    new LinkedList<FieldInfo>(bSortedByClass ? SortFields(fields) : fields);

                LinkedList<WireInfoAttribute> ll_wire_info = new LinkedList<WireInfoAttribute>();

                foreach (FieldInfo node in ll_fields)
                {
                    ll_wire_info.AddLast(GetWireInfo(node));
                }

                LinkedListNode<FieldInfo> field_ptr = ll_fields.First;
                LinkedListNode<WireInfoAttribute> info_ptr = ll_wire_info.First;
                int i = 0;

                while (field_ptr != null)
                {
                    LinkedListNode<FieldInfo> ftemp = field_ptr;
                    LinkedListNode<WireInfoAttribute> itemp = info_ptr;
                    field_ptr = field_ptr.Next;
                    info_ptr = info_ptr.Next;

                    // this is a field picked up in the default way
                    if (i < Fields.Length && ftemp.Value == Fields[i])
                    {
                        ++i;
                    }
                    // if it is forced, we keep it, otherwise, remove it here
                    else if (!itemp.Value.ForceSerialize)
                    {
                        parity_safety = false;
                        ll_fields.Remove(ftemp);
                        ll_wire_info.Remove(itemp);
                    }
                }

                if (i != Fields.Length)
                {
                    throw new Exception("We should have gotten a superset of fields passed in, so how did we " +
                        "not see every field that we already had?");
                }

                if (parity_safety)
                {
                    return;
                }

                // now we have the final list, convert to arrays
                Fields = new FieldInfo[ll_fields.Count];
                ll_fields.CopyTo(Fields, 0);
                WireInfo = new WireInfoAttribute[Fields.Length];
                ll_wire_info.CopyTo(WireInfo, 0);
                FuzzInfo = new Utilities.FuzzDataAttribute[Fields.Length];

                for (int j = 0; j < Fields.Length; j++)
                {
                    FuzzInfo[j] = GetFuzzInfo(Fields[j]);
                }
            }

            private static WireInfoAttribute GetWireInfo(FieldInfo field)
            {
                int len = field.GetCustomAttributes(typeof(WireInfoAttribute), false).Length;
                Debug.Assert(len == 0 || len == 1);
                if (len == 1)
                    return (WireInfoAttribute)field.GetCustomAttributes(typeof(WireInfoAttribute), false)[0];
                else
                    return WireInfoAttribute.None;
            }

            private static Utilities.FuzzDataAttribute GetFuzzInfo(FieldInfo field)
            {
                int len = field.GetCustomAttributes(typeof(Utilities.FuzzDataAttribute), false).Length;
                Debug.Assert(len == 0 || len == 1);
                if (len == 1)
                {
                    Utilities.FuzzDataAttribute fda = (Utilities.FuzzDataAttribute)
                        field.GetCustomAttributes(typeof(Utilities.FuzzDataAttribute), false)[0];
                    // to provide the most specific fuzzing, we bind to the type of the field
                    fda.BindType(field.FieldType);
                    // Actual gives us the more specific version of the fuzzer
                    return fda.Actual;
                }
                else
                    return null;
            }

            // Sorts the field list by base member class.  This is only a problem when we include
            // fields from base classes as well, which is not a default behavior.  The fields for
            // a given class are sorted correctly, but the order of the classes is reversed.  That
            // is, the first fields are from the child class, followed by its parent, and so on.
            // We need to reverse this, as I would expect the deepest inherited members should be
            // the first ones serialized.
            private FieldInfo[] SortFields(FieldInfo[] fields)
            {
                if (fields == null || fields.Length == 0)
                    return fields;

                ArrayList list = new ArrayList(fields.Length);
                int insertIdx = 0;
                System.Type lastType = fields[fields.Length-1].DeclaringType;

                // Bump this to the end of the array every time we find a new class
                for (int i = fields.Length - 1; i >= 0; i--)
                {
                    System.Type thisType = fields[i].DeclaringType;
                    if (thisType != lastType)
                    {
                        lastType = thisType;
                        insertIdx = list.Count;
                    }
                    list.Insert(insertIdx, fields[i]);
                }

                return (FieldInfo[])list.ToArray(typeof(FieldInfo));
            }

            /// <summary>
            /// Determines the index of the field with the given name.
            /// </summary>
            /// <param name="fieldName">The name of the field to find.</param>
            /// <returns>The index of the field with the given name.</returns>
            /// <exception cref="ArgumentOutOfRangeException">
            /// Thrown if no field can be found whose name matches the value passed in fieldName.
            /// </exception>
            public uint GetFieldIndex (string fieldName)
            {
                for (int i = 0; i < Fields.Length; ++i)
                {
                    if (Fields[i].Name == fieldName)
                    {
                        return (uint) i;
                    }
                }

                throw new ArgumentOutOfRangeException("fieldName", fieldName,
                    "This type does not contain a FieldInfo entry with the given name.");
            }

            /// <summary>
            /// Creates a FuzzDataAttribute for the given index, unless one already exists.
            /// </summary>
            /// <param name="i">The index to create at.</param>
            public void CreateFuzzData (int i)
            {
                if (FuzzInfo[i] == null)
                {
                    FuzzInfo[i] = new ServerTestFramework.Utilities.FuzzDataAttribute(false);
                    FuzzInfo[i].BindType(Fields[i].FieldType);
                    FuzzInfo[i] = FuzzInfo[i].Actual;
                }
            }
        }
        
        
        private bool EncryptionRequired
        {
            get
            {
                object[] attributes = this.GetType().GetCustomAttributes(typeof(WireDataEncryptionAttribute), true);
                if ((attributes == null) || (attributes.Length == 0)) return false;

                WireDataEncryptionAttribute attribute = (WireDataEncryptionAttribute)attributes[0];
                return this.SchemaVersion >= WireDataEncryptionAttribute.StringToVersion(attribute.AsOfSchemaVersion);
            }
        }

        /// <summary>How much to indent nested object and array members when converting to a string.</summary>
        private const int ToStringIndentStep = 2;

        /// <summary>
        /// Provide a formatted ToString method so that we can get good debug output in exceptions/events/logs
        /// this method uses reflection, and will be SLOW! Only use in exceptional cases, not in high performance codepaths.
        /// </summary>
        public virtual void ToString (StringBuilder str, int indent)
        {
            Type type = GetType();
            FieldCache index = (FieldCache)fieldCache[type];
            int newIndent = indent + ToStringIndentStep;
            int arrayIndent = newIndent + ToStringIndentStep;

            // ignore indent because it is either 0 or we are appending to a field string
            str.Append(type.Name);
            str.AppendLine(" {");

            for (int i = 0; i < index.Fields.Length; i++)
            {
                WireInfoAttribute wireinfo = index.WireInfo[i];

                // don't print things that aren't serialized
                if (!wireinfo.Serialize)
                {
                    continue;
                }

                FieldInfo field = index.Fields[i];
                object o = field.GetValue(this);

                // start with the field name
                str.Append(' ', newIndent);
                str.Append(field.Name);
                str.Append('=');
                
                if (o == null)
                {
                    str.AppendLine("null");
                }
                else if ((field.FieldType.IsArray) && (field.FieldType != typeof(string)) && (field.FieldType != typeof(byte[])))
                {
                    Array oArray = o as Array;
                    int actualArraySize = oArray.Length;

                    str.Append(field.FieldType.GetElementType().Name);
                    str.Append('[');
                    str.Append(actualArraySize);
                    str.AppendLine("] {");

                    for (int j = 0; j < actualArraySize; j++)
                    {
                        object val = oArray.GetValue(j);

                        str.Append(' ', arrayIndent);
                        str.Append('[');
                        str.Append(j);
                        str.Append("]=");

                        // Check for array of complex type
                        WireData valWireData = val as WireData;
                        if (valWireData != null)
                        {
                            valWireData.ToString(str, arrayIndent);
                            str.AppendLine();
                        }
                        else
                        {
                            str.AppendLine(val.ToString());
                        }
                    }
                }
                else
                {
                    // Check for complex type
                    WireData oWireData = o as WireData;
                    if (oWireData != null)
                    {
                        oWireData.ToString(str, newIndent);
                        str.AppendLine();
                    }
                    else
                    {
                        byte[] oByteArray = o as byte[];
                        if (oByteArray != null)
                        {
                            str.AppendLine(ServerTestFramework.Utilities.Hexer.tohex(oByteArray));
                        }
                        else
                        {
                            str.AppendLine(o.ToString());
                        }
                    }
                }
            }

            str.Append(' ', indent);
            str.Append('}');
        }

        public override string ToString ()
        {
            return ToString(0);
        }

        public virtual string ToString (int indent)
        {
            StringBuilder sb = new StringBuilder();
            ToString(sb, indent);
            return sb.ToString();
        }

    }

    /// <summary>
    /// Attribute placed on fields of a class derived from WireData to add context to the field in order to serialze it
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class WireInfoAttribute : Attribute
    {
        /// <summary>
        /// Used to specify a constant size for an array.
        /// </summary>
        public int ArraySize = -1;

        /// <summary>
        /// Used to specify which other field in a <c>WireData</c> class specifies the size of the array or string this attribute is put on.
        /// </summary>
        public string SizeParam = null;

        /// <summary>
        /// Include the Null in a varible length string and add 1 to it's length variable (if there is one)
        /// </summary>
        public bool NullTerminated = false;

        /// <summary>
        /// Whether the string represents a Hex number
        /// </summary>
        public bool HexString = false;

        /// <summary>
        /// Use unicode Encoding instead of the default (UTF8)
        /// </summary>
        public bool UnicodeEncoded = false;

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

        public bool WriteOnlyVarLenString = false;
        public bool Serialize=true;
        public bool OnlySerializeIfNotEmpty=false;
        private long _min = 0;
        private long _max = 0;
        public bool MaxSet = false;
        public bool MinSet = false;

        /// <summary>If true, forces this field to be picked up for serialization.</summary>
        public bool ForceSerialize = false;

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

        /// <summary>
        /// An static instance of <c>WireInfoAttribute</c> with all values set to defaults.
        /// </summary>
        public static WireInfoAttribute None = new WireInfoAttribute();
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple=false)]
    public class WireDataInfoAttribute : Attribute
    {
        public bool Serialize=true;
    }
}
