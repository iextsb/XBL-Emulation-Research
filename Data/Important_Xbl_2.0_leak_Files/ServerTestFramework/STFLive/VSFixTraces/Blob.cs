// 
// Blob.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Blob class
// Xbox Online Service
//
// Represents a byte array, but provides lots of helpers for dealing with it, including 
// equality, to/from string, implicit casting, hashcodes, xml serialization, and more.

using System;
using System.Text;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace STF.common.utilities2
{
    // ------------------------------------------------------------------------------
    // class Blob
    //
    // This is a lightweight wrapper around byte[].  It provides lots of nice functions 
    // and helpers, but DOES NOT DEEP CLONE the original array or blob. So if you make a 
    // blob around a byte array and then change the byte array, your blob will change.  
    // Ditto if you create a new blob from another blob.  
    // ------------------------------------------------------------------------------
    public struct Blob : IEquatable<Blob>, IComparable<Blob>, IXmlSerializable
    {
        private byte[] _value;

        public static Blob Empty
        {
            get { return new Blob(); }
        }

        private Blob(byte[] value)
        {
            _value = value;
        }

        private Blob(string s)
        {
            if (String.IsNullOrEmpty(s))
                throw new ArgumentException("s cannot be null");

            if (s.StartsWith("0x"))
                s = s.Substring(2);

            if ((s.Length % 2) == 1)
                s = "0" + s;

            _value = new byte[s.Length / 2];
            for (int i = 0; i < s.Length / 2; i++)
            {
                _value[i] = (byte)((unhex(s[i*2]) << 4) + unhex(s[i*2+1]));
            }
        }

        private static byte unhex(char c)
        {
            if (c >= '0' && c <= '9')
                return (byte)(c - '0');
            else if (c >= 'a' && c <= 'f')
                return (byte)(c - 'a' + 10);
            else if (c >= 'A' && c <= 'F')
                return (byte)(c - 'A' + 10);
            throw new FormatException("Invalid hex character: " + c);
        }

        public int Length
        {
            get 
            { 
                return (_value != null) ? _value.Length : 0; 
            }
        }

        public byte this[int i]
        {
            get { return _value[i]; }
            set { _value[i] = value; }
        }

        public override int GetHashCode()
        {
            if (_value == null)
                return 0;

            int hashCode = _value[0];
            for(int i = 1; i < _value.Length; i++)
            {
                // 1718205583 is prime
                hashCode = hashCode * 1718205583 + _value[i];
            }
            return hashCode;
        }

        public static implicit operator Blob(byte[] value)
        {
            return new Blob(value);
        }

        public static implicit operator byte[](Blob blob)
        {
            return blob._value;
        }

        public static bool operator ==(Blob b1, Blob b2)
        {
            return b1.Equals(b2);
        }

        public static bool operator !=(Blob b1, Blob b2)
        {
            return !b1.Equals(b2);
        }

        public override bool Equals(object o)
        {
            if (o == null) 
                return base.Equals(o);
            if (!(o is Blob))
                throw new InvalidCastException("The object argument is not a Blob object");
            return Equals((Blob)o);
        }

        public bool Equals(Blob other)
        {
            return CompareTo(other) == 0;
        }

        public int CompareTo(Blob other)
        {
            if (this.Length == 0 && other.Length == 0)
            {
                return 0;
            }
            else if (this.Length == 0)
            {
                return -1;
            }
            else if (other.Length == 0)
            {
                return 1;
            }
            else if (this.Length != other.Length)
            {
                // bit odd, but what else to do?
                return this.Length - other.Length;
            }
            else
            {
                for (int i = 0; i < this.Length; i++)
                {
                    if (this[i] != other[i])
                    {
                        return this[i] - other[i];
                    }
                }
                return 0;
            }
        }

        public static Blob Parse(string s)
        {
            return new Blob(s);
        }

        public static bool TryParse(string s, out Blob blob)
        {
            try
            {
                blob = Blob.Parse(s);
                return true;
            }
            catch
            {
                blob = new Blob();
                return false;
            }
        }           

        public void ReadXml(XmlReader reader)
        {
            string s = reader.ReadElementContentAsString();

        }

        public void WriteXml(XmlWriter writer)
        {
            writer.WriteValue(_value.ToString());
        }

        public XmlSchema GetSchema()
        {
            return (null);
        }

        private readonly static char[] _hexCharLookup = new char[] { 
            '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'A', 'B', 'C', 'D', 'E', 'F' 
        };

        public override string ToString()
        {
            if (_value == null)
                return String.Empty;

            char[] charstr = new char[_value.Length * 2];
            int charPos = 0;
            for (int i = 0; i < _value.Length; i++)
            {
                byte v = _value[i];
                charstr[charPos++] = _hexCharLookup[(v & 0xF0) >> 4];
                charstr[charPos++] = _hexCharLookup[(v & 0x0F)];
            }
            return new string(charstr);
        }

    }

}
