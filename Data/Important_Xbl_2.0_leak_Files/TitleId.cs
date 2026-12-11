using System;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Xml;
using System.Xml.Serialization;
using System.Xml.Schema;

namespace xonline.common.service
{
    [ComVisible(false)]
    [XmlSchemaProvider("TitleIdSchema")]
    [WireInfo(SerializeAs = typeof(uint))]
    public partial struct TitleId : IEquatable<TitleId>, IXmlSerializable
    {
        private uint _value;

        private TitleId(uint value)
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
            return "0x" + _value.ToString("X08");
        }

        public static implicit operator TitleId(uint value)
        {
            return new TitleId(value);
        }

        public static implicit operator uint(TitleId titleId)
        {
            // convert a TitleId to uint
            return titleId._value;
        }

        #region IEquatable<TitleId> Members

        public bool Equals(TitleId other)
        {
            return _value == other._value;
        }

        #endregion

        public static TitleId Parse(string s)
        {
            if (s.StartsWith("0x", true, CultureInfo.CurrentCulture)) s = s.Substring(2);
            return new TitleId(Convert.ToUInt32(s, 16));
        }

        public static bool TryParse(string s, out TitleId titleId)
        {
            try
            {
                titleId = TitleId.Parse(s);
                return true;
            }
            catch
            {
                titleId = new TitleId(0);
                return false;
            }
        }           
        #region IXmlSerializable Members

        public void ReadXml(XmlReader reader)
        {
            _value = (uint) XmlConvert.ToUInt32(reader.ReadElementContentAsString());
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

        public static XmlQualifiedName TitleIdSchema(XmlSchemaSet xs)
        {
            return new XmlQualifiedName("unsignedInt", XmlSchema.Namespace);
        }

        public ushort PublisherID
        {
            get { return (ushort)(_value >> 16); }
        }
    }
}
