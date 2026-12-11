using System;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Xml;
using System.Xml.Serialization;
using System.Xml.Schema;

namespace xonline.common.service
{
    [ComVisible(false)]
    [XmlSchemaProvider("PuidSchema")]
    [WireInfo(SerializeAs=typeof(ulong))]
    public partial struct Puid : IEquatable<Puid>, IXmlSerializable
    {
        private ulong _value;

        private Puid(ulong value)
        {
            _value = value;
        }

        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }

        public override string ToString()
        {
            // the one way to display an HResult
            return "0x" + _value.ToString("X016");
        }

        public static implicit operator Puid(ulong value)
        {
            return new Puid(value);
        }

        public static implicit operator ulong(Puid Puid)
        {
            // convert a puid to ulong
            return Puid._value;
        }


        // explicit cast...
        public static explicit operator Puid(long value)
        {
            return new Puid((ulong)value);
        }

        public static explicit operator long(Puid Puid)
        {
            return (long)Puid._value;
        }

        #region IEquatable<Puid> Members

        public bool Equals(Puid other)
        {
            return _value == other._value;
        }

        #endregion

        public static Puid Parse(string s)
        {
            if (s.StartsWith("0x", true, CultureInfo.CurrentCulture)) s = s.Substring(2);
            return new Puid(Convert.ToUInt64(s, 16));
        }

        public static bool TryParse(string s, out Puid Puid)
        {
            try
            {
                Puid = Puid.Parse(s);
                return true;
            }
            catch
            {
                Puid = new Puid(0);
                return false;
            }
        }

        #region IXmlSerializable Members
        
        public void ReadXml(XmlReader reader)
        {
            _value = (ulong) XmlConvert.ToUInt64(reader.ReadElementContentAsString());
        }

        public void WriteXml(XmlWriter writer)
        {
            writer.WriteValue(_value.ToString());
        }

        public XmlSchema GetSchema()
        {
            return (null);
        }

        #endregion
        
        public static XmlQualifiedName PuidSchema(XmlSchemaSet xs)
        {
            return new XmlQualifiedName("unsignedLong", XmlSchema.Namespace);
        }
    }
}
