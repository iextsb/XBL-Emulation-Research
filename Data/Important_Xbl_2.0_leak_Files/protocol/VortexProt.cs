// VortexProt.cs
//
// Copyright (c) 2010 Microsoft Corporation. All Rights Reserved.
// Xbox Live
// Author: kgoodier 02/2010
//
// Definitions (and parsing code) for Vortex's binary protocol. This is a pretty compact 
// protocol, perhaps it will get used outside of the Vortex and distributed monitoring 
// world.
//
// This is not WireData, by the way. It's self-describing and doesn't, currently, have a 
// manifest or attributed classes describing all the various messages. 
//
// See http://xblwiki/default.aspx/XboxLive/VortexProtocol.html for spec.
//
   
using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Net;

using xonline.common.service;
using xonline.common.utilities2;

namespace xonline.common.protocol 
{

    // ----------------------------------------------------------------------------------
    // VortexBinaryReader
    //
    // Extends the basic BinaryReader, which only provides a signed 32-bit version of 
    // Read7BitEncodedXXX.  We need an unsigned 64-bit version.
    // ----------------------------------------------------------------------------------
    public class VortexBinaryReader : BinaryReader
    {
        public VortexBinaryReader(Stream inStream)
            : base(inStream)
        {
        }

        public ulong Read7BitEncodedUInt64()
        {
            byte b;
            ulong num = 0;
            int dataBits = 0;
            do
            {
                if (dataBits > 64)
                {
                    throw new FormatException("Invalid 7-bit encoding format: too many bits");
                }
                b = this.ReadByte();
                num |= (ulong)(b & 0x7f) << dataBits;
                dataBits += 7;
            }
            while ((b & 0x80) != 0);
            return num;
        }

        public long Read7BitEncodedInt64()
        {
            ulong num = Read7BitEncodedUInt64();
            return unchecked((long)FromZigZag(num));
        }

        public ulong FromZigZag(ulong v)
        {
            // Must right-shift with a signed left-hand-side, to ensure an arithmetic 
            // shift. Basically, we want all 0's if LSB is 0 or all 1's if LSB is 1. I 
            // can't find anything that left-shifts and extends with 1's instead of 0's.  
            // 
            // Note the cast to a long is the magic here, a right-shift of a signed number 
            // is an arithmetic shift that will leave 1s behind.
            ulong signbitmask = (ulong)((long)(v << 63) >> 63);

            // Must right-shift with an unsigned left-hand-side, to ensure a logical 
            // shift. We don't want to extend the sign bit here.
            return (v >> 1) ^ signbitmask;
        }

        public byte[] ReadBlob()
        {
            ulong count = Read7BitEncodedUInt64();
            return ReadBytes((int)count);
        }

        public object ReadVxField(out uint fieldType, out uint fieldId)
        {
            ReadVxFieldTypeId(out fieldType, out fieldId);
            return ReadVxFieldValue(fieldType);
        }

        // @@@ ReadString?

        public void ReadVxFieldTypeId(out uint fieldType, out uint fieldId)
        {
            ulong fieldTypeId = Read7BitEncodedUInt64();
            fieldType = (uint)(fieldTypeId & VxProtocol.c_FieldTypeMask);
            fieldId = (uint)(fieldTypeId >> VxProtocol.c_FieldTypeShift);
        }

        public object ReadVxFieldValue(uint fieldType)
        {
            // Read field-value
            switch (fieldType)
            {
            case (uint)VxProtocol.VxFieldType.Terminator:
                return null;

            case (uint)VxProtocol.VxFieldType.VarInt:
                return Read7BitEncodedUInt64();

            case (uint)VxProtocol.VxFieldType.Blob:
                return ReadBlob();

            case (uint)VxProtocol.VxFieldType.Single:
                return ReadSingle();

            case (uint)VxProtocol.VxFieldType.Double:
                return ReadDouble();

            case (uint)VxProtocol.VxFieldType.String:
                return UTF8Encoding.UTF8.GetString(ReadBlob());

            case (uint)VxProtocol.VxFieldType.SVarInt:
                return Read7BitEncodedInt64();

            case (uint)VxProtocol.VxFieldType.Special:
                {
                    uint specialFieldType;
                    uint specialFieldId;
                    SpecialField specialField = new SpecialField();

                    ReadVxFieldTypeId(out specialFieldType, out specialFieldId);
                    specialField.Value = ReadVxFieldValue(specialFieldType);
                    specialField.Id = specialFieldId;
                    return specialField;
                }

            default:
                throw new Exception("Unknown field type " + fieldType); // @@@
            }
        }

    }

    // ----------------------------------------------------------------------------------
    // VortexBinaryWriter
    //
    // Extends the basic BinaryWriter, which only provides a signed 32-bit version of 
    // Write7BitEncodedXXX.  We need an unsigned 64-bit version.
    // ----------------------------------------------------------------------------------
    public class VortexBinaryWriter : BinaryWriter
    {
        public VortexBinaryWriter(Stream inStream)
            : base(inStream)
        {
        }

        public void Write7BitEncodedUInt64(ulong v)
        {
            while (v >= 0x80)
            {
                Write((byte)(v | 0x80));
                v = v >> 7;
            }
            Write((byte)v);
        }

        public void Write7BitEncodedInt64(long v)
        {
            ulong num = ToZigZag(unchecked((ulong)v));
            Write7BitEncodedUInt64(num);
        }

        private ulong ToZigZag(ulong v)
        {
            // Must right-shift with a signed left-hand-side, to ensure an arithmetic 
            // shift. Basically, we want all 0's if MSB is 0 or all 1's if MSB is 1. 
            ulong signbitmask = (ulong)((long)v >> 63);
            return (v << 1) ^ signbitmask;
        }

        private void WriteVxFieldTypeId(uint fieldType, uint fieldId)
        {
            // 29 bits is max
            if (fieldId > 0x1FFFFFFF)
            {
                throw new ArgumentOutOfRangeException("Maximum value for field id is 29 bits, or 536870911. " + fieldId + " is out of range.", "fieldId");
            }
            ulong v = ((ulong)fieldId << VxProtocol.c_FieldTypeShift) | (ulong)(fieldType & VxProtocol.c_FieldTypeMask);
            Write7BitEncodedUInt64(v);
        }

        public void WriteBlob(byte[] blob)
        {
            Write7BitEncodedUInt64((ulong)blob.Length);
            Write(blob);
        }

        // Helpers

        public void WriteVxField(uint fieldId, ulong v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.VarInt, fieldId);
            Write7BitEncodedUInt64(v);
        }

        public void WriteVxField(uint fieldId, long v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.SVarInt, fieldId);
            Write7BitEncodedInt64((long)v);
        }

        public void WriteVxField(uint fieldId, uint v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.VarInt, fieldId);
            Write7BitEncodedUInt64((ulong)v);
        }

        public void WriteVxField(uint fieldId, int v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.SVarInt, fieldId);
            Write7BitEncodedInt64((long)v);
        }

        public void WriteVxField(uint fieldId, ushort v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.VarInt, fieldId);
            Write7BitEncodedUInt64((ulong)v);
        }

        public void WriteVxField(uint fieldId, short v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.SVarInt, fieldId);
            Write7BitEncodedInt64((long)v);
        }

        public void WriteVxField(uint fieldId, byte v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.VarInt, fieldId);
            Write7BitEncodedUInt64((ulong)v);
        }

        public void WriteVxField(uint fieldId, sbyte v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.SVarInt, fieldId);
            Write7BitEncodedInt64((long)v);
        }

        public void WriteVxField(uint fieldId, byte[] v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.Blob, fieldId);
            WriteBlob(v);
        }

        public void WriteVxField(uint fieldId, float v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.Single, fieldId);
            Write(v);
        }

        public void WriteVxField(uint fieldId, double v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.Double, fieldId);
            Write(v);
        }

        public void WriteVxField(uint fieldId, string v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.String, fieldId);
            WriteBlob(UTF8Encoding.UTF8.GetBytes(v));
        }

        public void WriteVxField(uint fieldId, SpecialField sf)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.Special, fieldId);
            WriteVxField(sf.Id, sf.Value);
        }

        public void WriteVxField(uint fieldId, Guid v)
        {
            WriteVxFieldTypeId((int)VxProtocol.VxFieldType.Blob, fieldId);
            WriteBlob(v.ToByteArray());
        }

        public void WriteVxField(uint fieldId, DateTime dt)
        {
            WriteVxField(fieldId, (ulong)dt.ToFileTimeUtc());
        }

        public void WriteVxField(uint fieldId, object o)
        {
            if (o == null)
                WriteVxFieldTypeId((int)VxProtocol.VxFieldType.Terminator, fieldId);
            else if (o is byte)
                WriteVxField(fieldId, (byte)o);
            else if (o is sbyte)
                WriteVxField(fieldId, (sbyte)o);
            else if (o is short)
                WriteVxField(fieldId, (short)o);
            else if (o is ushort)
                WriteVxField(fieldId, (ushort)o);
            else if (o is int)
                WriteVxField(fieldId, (int)o);
            else if (o is uint)
                WriteVxField(fieldId, (uint)o);
            else if (o is long)
                WriteVxField(fieldId, (long)o);
            else if (o is ulong)
                WriteVxField(fieldId, (ulong)o);
            else if (o is float)
                WriteVxField(fieldId, (float)o);
            else if (o is double)
                WriteVxField(fieldId, (double)o);
            else if (o is string)
                WriteVxField(fieldId, (string)o);
            else if (o is byte[])
                WriteVxField(fieldId, (byte[])o);
            else if (o is SpecialField)
                WriteVxField(fieldId, (SpecialField)o);
            else if (o is Blob)
                WriteVxField(fieldId, (byte[])o);
            else if (o is Guid)
                WriteVxField(fieldId, (Guid)o);
            else if (o is DateTime)
                WriteVxField(fieldId, (DateTime)o);
            else if (o is char)
                WriteVxField(fieldId, new string(new char[] { (char)o }));
            else if (o is char[])
                WriteVxField(fieldId, new string((char[])o));
            else if (o is IPAddress)
                WriteVxField(fieldId, (byte[])((IPAddress)o).GetAddressBytes());
            else if (o is Floken)
                WriteVxField(fieldId, (ulong)((Floken)o).FlowToken);
            else
                throw new ArgumentException("Unknown field type " + o.GetType().ToString() + ": " + o.ToString());

        }

    }


    // ----------------------------------------------------------------------------------
    // VxEvent
    //
    // This is a generic representation of any binary message sent with the 
    // VortexProtocol. Since it is NOT a well-defined message type, it can be used to 
    // represent any incoming message, known or unknown.
    //
    // This class is best used to provide random-access (by ordinal) to the field
    // values. If you need more of wiredata scenario, where you already know the 
    // exact format of the message/event, then you should write some code to handle
    // that explicitly. It will be faster.
    //
    // ----------------------------------------------------------------------------------
    public class VxEvent
    {
        public const char c_ProducerEventSeparator = '@';
        public const uint c_MaxFieldOrdinal = 256;

        public Blob ProducerId
        {
            get { return _ProducerId; }
        }

        public uint EventId 
        {
            get { return _EventId; }
        }

        public DateTime Timestamp
        {
            get { return _Timestamp; }
        }

        public string LogStringId 
        {
            get 
            { 
                if (_LogStringId == null)
                {
                    // Return "ProducerId@EventId" in lieue of a pretty LogStringId
                    _LogStringId = _ProducerId.ToString() + c_ProducerEventSeparator + _EventId.ToString();
                }
                return _LogStringId;
            }
            set 
            { 
                _LogStringId = value; 
            }
        }

        public VortexFieldCollection EventFields
        {
            get { return _FieldCollection; }
        }

        public VxEvent(VortexBinaryReader inStream)
            : this(inStream, Blob.Empty, 0)
        {
        }

        public VxEvent(VortexBinaryReader inStream, Blob lastProducerId, long timestampBase)
        {
            Blob producerId = inStream.ReadBlob();
            _EventId = (uint)inStream.Read7BitEncodedUInt64();
            long timestampDelta = inStream.Read7BitEncodedInt64();
            _Timestamp = DateTime.FromFileTimeUtc(timestampBase + timestampDelta);
            _LogStringId = null;  // requires a manifest

            // Encoded run of producer ids, use last seen one if this one isn't present
            if (producerId.Length == 0)
            {
                _ProducerId = lastProducerId;
            }
            else
            {
                _ProducerId = producerId;
            }

            // Read event fields
            _FieldCollection = new VortexFieldCollection();
            while (true)
            {
                // Read field-type-id
                uint fieldType;
                uint fieldId;
                object val;

                val = inStream.ReadVxField(out fieldType, out fieldId);
                if (val == null)
                {
                    // We're done. Get out of here.
                    return;
                }
                _FieldCollection.AddField(fieldType, fieldId, val);
            }
        }

        public VxEvent(Blob producerId, uint eventId, DateTime timestamp)
        {
            _ProducerId = producerId;
            _EventId = eventId;
            _Timestamp = timestamp;
            _LogStringId = null;  // requires a manifest
            _FieldCollection = new VortexFieldCollection();
        }

        public VxEvent Clone()
        {
            VxEvent result = new VxEvent(_ProducerId, _EventId, _Timestamp);

            result._LogStringId = _LogStringId;
            result._FieldCollection = _FieldCollection.Clone();

            return result;
        }

        public void WriteStream(VortexBinaryWriter bw)
        {
            WriteStream(bw, Blob.Empty, 0);
        }

        public void WriteStream(VortexBinaryWriter bw, Blob lastProducerId, long timestampBase)
        {
            long timestampDiff = Timestamp.ToFileTimeUtc() - timestampBase;

            // Event headers
            if (lastProducerId == ProducerId)
            {
                // Encode a run.
                bw.Write((byte)0);
            }
            else
            {
                bw.WriteBlob(ProducerId);
            }
            bw.Write7BitEncodedUInt64(EventId);
            bw.Write7BitEncodedInt64(timestampDiff);
            
            // Fields
            EventFields.WriteStream(bw);

            // Terminator
            bw.Write((byte)0);
        }

        public override string ToString()
        {
            return ToString(true);
        }

        public string ToString(bool fIncludeTimestamp)
        {
            // [ClientTimestamp]|LogStringId|EventFields...

            StringBuilder sb = new StringBuilder(500);
            if (fIncludeTimestamp)
            {
                sb.Append(XDateTime.ToString(_Timestamp));
                sb.Append("|");
            }
            sb.Append(LogStringId);
            string fieldsStr = EventFields.ToString();
            if (!String.IsNullOrEmpty(fieldsStr))
            {
                sb.Append("|");
                sb.Append(fieldsStr);
            }
            return sb.ToString();
        }

        private Blob _ProducerId;
        private uint _EventId;
        private DateTime _Timestamp;
        private string _LogStringId;
        private VortexFieldCollection _FieldCollection;


        // ------------------------------------------------------------------------------
        // class VortexFieldCollection
        //
        // This represents a single-namespace's worth of fields. They are stored in a 
        // generic object form, but will always be a ulong, byte[], float, or double.  
        //
        // It is random-access by ordinal field id.
        // ------------------------------------------------------------------------------
        public class VortexFieldCollection
        {
            private Dictionary<uint, object> _fieldValues;
            private HashSet<uint> _specialFieldOrdinals;
            private uint _maxFieldOrdinal = 0;

            public int Count
            {
                get
                {
                    return _fieldValues.Count;
                }
            }

            public uint MaxFieldOrdinal
            {
                get
                {
                    return _maxFieldOrdinal;
                }
                set
                {
                    // The manifest may specify more fields, and this will help 
                    // ToString().
                    _maxFieldOrdinal = value;
                }
            }

            public uint[] SpecialFieldOrdinals
            {
                get 
                {
                    // @@@ if only we had Linq, we could just do 
                    // _specialFieldOrdinals.ToArray();
                    var list = new List<uint>();
                    foreach (uint i in _specialFieldOrdinals)
                    {
                        list.Add(i);
                    }
                    return list.ToArray();
                }
            }

            public VortexFieldCollection()
            {
                _fieldValues = new Dictionary<uint, object>(16); // rough guess of size
                _specialFieldOrdinals = new HashSet<uint>();
                _maxFieldOrdinal = 0;
            }

            public VortexFieldCollection Clone()
            {
                VortexFieldCollection result = new VortexFieldCollection();

                foreach (var field in _fieldValues)
                {
                    result._fieldValues.Add(field.Key, field.Value);
                }

                foreach (var item in _specialFieldOrdinals)
                {
                    result._specialFieldOrdinals.Add(item);
                }

                result._maxFieldOrdinal = _maxFieldOrdinal;

                return result;
            }

            public void AddField(uint fieldOrdinal, object fieldValue)
            {
                _fieldValues[fieldOrdinal] = fieldValue;
                if (fieldValue is SpecialField)
                {
                    _specialFieldOrdinals.Add(fieldOrdinal);
                }
                _maxFieldOrdinal = Math.Max(fieldOrdinal, _maxFieldOrdinal);
            }

            public void AddField(uint fieldType, uint fieldOrdinal, object fieldValue)
            {
                _fieldValues[fieldOrdinal] = fieldValue;
                if (fieldType == (uint)VxProtocol.VxFieldType.Special)
                {
                    _specialFieldOrdinals.Add(fieldOrdinal);
                }
                _maxFieldOrdinal = Math.Max(fieldOrdinal, _maxFieldOrdinal);
            }

            public void RemoveField(uint fieldOrdinalRemove, bool fShift)
            {
                if (!_fieldValues.ContainsKey(fieldOrdinalRemove))
                {
                    return;
                }

                // Build new dictionaries, since we may have to shift all the keys anyway 
                // or we may have removed the max ordinal. This is easier.
                Dictionary<uint, object> oldFieldValues = _fieldValues;
                uint oldMaxFieldOrdinal = _maxFieldOrdinal;

                _fieldValues = new Dictionary<uint, object>(oldFieldValues.Count);
                _specialFieldOrdinals = new HashSet<uint>();
                _maxFieldOrdinal = 0;

                uint shiftVal = 0;
                for (uint fieldId = 1; fieldId <= oldMaxFieldOrdinal; fieldId++)
                {
                    if (fieldId == fieldOrdinalRemove)
                    {
                        // This is the field we're removing
                        if (fShift)
                        {
                            shiftVal = 1;
                        }
                    }
                    else
                    {
                        uint newOrdinal = (uint)(fieldId - shiftVal);

                        object v;
                        if (!oldFieldValues.TryGetValue(fieldId, out v))
                            continue;

                        AddField(newOrdinal, v);
                    }
                }
            }

            public override string ToString()
            {
                StringBuilder sb = new StringBuilder(500);
                string sep = "";

                // Fields start at 1, not 0. We need to fill missing fields with the 
                // separator.
                // We also cap the max number of fields to 256 when converting to a 
                // string.
                uint maxFields = Math.Min(VxEvent.c_MaxFieldOrdinal, MaxFieldOrdinal);
                for (uint fieldId = 1; fieldId <= maxFields; fieldId++)
                {

                    sb.Append(sep);
                    sep = "|";

                    object v;
                    if (!_fieldValues.TryGetValue(fieldId, out v))
                        continue;

                    if (v is SpecialField)
                    {
                        v = ((SpecialField)v).Value;
                    }

                    if (v == null)
                        continue;
                    else if (v is ulong)
                        sb.Append(((ulong)v).ToString("X"));
                    else if (v is uint)
                        sb.Append(((uint)v).ToString("X"));
                    else if (v is ushort)
                        sb.Append(((ushort)v).ToString("X"));
                    else if (v is byte)
                        sb.Append(((byte)v).ToString("X"));
                    else if (v is byte[])
                        sb.Append(((Blob)(byte[])v).ToString());
                    else if (v is DateTime)
                        sb.Append(XDateTime.ToString((DateTime)v));
                    else
                    {
                        // Everything else is fine in its native format (right?)
                        sb.Append(v.ToString());
                    }
                }
                return sb.ToString();
            }

            public void WriteStream(VortexBinaryWriter bw)
            {
                // No ordering guarantees, don't do anything for "missing" ordinals, of 
                // course.
                foreach (var kvp in _fieldValues)
                {
                    bw.WriteVxField(kvp.Key, kvp.Value);
                }
            }

            // Generic accessor where you don't know the specific type, you just want the 
            // generic version. This will always return one of the following types:
            // * ulong
            // * long
            // * byte[]
            // * float
            // * double
            // * string
            // * SpecialField
            //

            public object GetField(uint fieldId)
            {
                object val;
                if (!_fieldValues.TryGetValue(fieldId, out val))
                {
                    throw new IndexOutOfRangeException("Field " + fieldId + " not found.");
                }
                return val;
            }

            public bool TryGetField(uint fieldId, out object val)
            {
                return _fieldValues.TryGetValue(fieldId, out val);
            }

            // These accessors are for when you know the specific type and want to read 
            // it.
            public ushort GetUInt16(uint fieldId)
            {
                return (ushort)(ulong)GetField(fieldId);
            }

            public uint GetUInt32(uint fieldId)
            {
                return (uint)(ulong)GetField(fieldId);
            }

            public ulong GetUInt64(uint fieldId)
            {
                return (ulong)GetField(fieldId);
            }

            public short GetInt16(uint fieldId)
            {
                return (short)(long)GetField(fieldId);
            }

            public int GetInt32(uint fieldId)
            {
                return (int)(long)GetField(fieldId); 
            }

            public long GetInt64(uint fieldId)
            {
                return (long)(long)GetField(fieldId);
            }

            public sbyte GetSByte(uint fieldId)
            {
                return (sbyte)(long)GetField(fieldId);
            }

            public byte GetByte(uint fieldId)
            {
                return (byte)(ulong)GetField(fieldId);
            }

            public float GetSingle(uint fieldId)
            {
                return (float)GetField(fieldId);
            }

            public double GetDouble(uint fieldId)
            {
                return (double)GetField(fieldId);
            }

            public byte[] GetBytes(uint fieldId)
            {
                return (byte[])GetField(fieldId);
            }

            public string GetString(uint fieldId)
            {
                return (string)GetField(fieldId);
            }

            public SpecialField GetSpecialField(uint fieldId)
            {
                return (SpecialField)GetField(fieldId);
            }

            // Some helper accessors, but not strictly necessary

            public Guid GetGuid(uint fieldId)
            {
                byte[] buf = (byte[])GetField(fieldId);
                return new Guid(buf);
            }

            public DateTime GetDateTime(uint fieldId)
            {
                long ft = (long)GetUInt64(fieldId);
                return DateTime.FromFileTimeUtc(ft);
            }
        }

    }

    // ------------------------------------------------------------------------------
    // class SpecialField
    //
    // ------------------------------------------------------------------------------
    public class SpecialField
    {
        public uint Id;
        public object Value;
    }

    // ----------------------------------------------------------------------------------
    // VxProtocol
    //
    // Main entry point for reading a binary Vortex protocol message. Right now, it 
    // assumes you want a generic representation of the events in the message with 
    // random-access to the individual fields by ordinal.
    // ----------------------------------------------------------------------------------
    public class VxProtocol
    {
        public const int c_FieldTypeShift = 3;
        public const int c_FieldTypeMask = (1 << c_FieldTypeShift) - 1;

        public enum VxProtocolType : byte
        {
            Etx = 1
        };

        // Only get 3 bits for this value in the protocol
        public enum VxFieldType : uint
        {
            Terminator = 0,
            VarInt = 1,
            Blob = 2,
            Single = 3,
            Double = 4,
            String = 5,
            SVarInt = 6,
            Special = 7,
        };

        public enum VxSpecialFieldTypeId : uint
        {
            VortexDeletedField = 1,    // Vortex should delete this field and shift ordinals
        }

        public static List<VxEvent> ReadStream(Stream inStream)
        {
            VortexBinaryReader br = new VortexBinaryReader(inStream);

            byte protocolType = br.ReadByte();
            switch (protocolType)
            {
                case (byte)VxProtocolType.Etx:
                    return ReadEtxStream(br);
                default:
                    throw new InvalidOperationException("Unrecognized protocol type " + protocolType);
            }
        }

        private static List<VxEvent> ReadEtxStream(VortexBinaryReader inStream)
        {
            // @@@ fixed or varint?
            long timestampBase = inStream.ReadInt64();

            List<VxEvent> eventList = new List<VxEvent>();
            try
            {
                // Give it a default value
                Blob lastProducerId = new Blob();

                // Note: instream.BaseStream.Position is supported for MemoryStreams, but 
                // not supported for HttpRequestStreams. Boo! So I guess we just have to 
                // read until an EndOfStreamException?

                if (inStream.BaseStream.CanSeek)
                {
                    while (inStream.BaseStream.Position < inStream.BaseStream.Length)
                    {
                        // @@@ Note: if we implement special fields that span multiple events
                        // then we'll need to store that knowledge and pass it to future events.
                        var msg = new VxEvent(inStream, lastProducerId, timestampBase);
                        lastProducerId = msg.ProducerId;
                        eventList.Add(msg);
                    }
                }
                else
                {
                    // wait for the exception...
                    while (true)
                    {
                        // @@@ Note: if we implement special fields that span multiple events
                        // then we'll need to store that knowledge and pass it to future events.
                        var msg = new VxEvent(inStream, lastProducerId, timestampBase);
                        lastProducerId = msg.ProducerId;
                        eventList.Add(msg);
                    }
                }

            }
            catch (EndOfStreamException)
            {
                // walked off end. any way to tell caller this but still return a valid 
                // list?
                if (eventList.Count == 0)
                    throw;
            }

            return eventList;
        }
    }

}
