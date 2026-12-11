using System;
using System.Runtime.InteropServices;
using System.Globalization;

namespace xonline.common.service
{
    [ComVisible(false)]
    public partial struct OfferId : IEquatable<OfferId>
    {
        private ulong _value;

        private OfferId(ulong value)
        {
            _value = value;
        }

        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }

        public override string ToString()
        {
            // the one way to display an OfferId
            return "0x" + _value.ToString("X016");
        }

        public static implicit operator OfferId(ulong value)
        {
            return new OfferId(value);
        }

        public static implicit operator ulong(OfferId OfferId)
        {
            // convert a OfferId to ulong
            return OfferId._value;
        }

        #region IEquatable<OfferId> Members

        public bool Equals(OfferId other)
        {
            return _value == other._value;
        }

        #endregion

        public static OfferId Parse(string s)
        {
            if (s.StartsWith("0x", true, CultureInfo.CurrentCulture)) s = s.Substring(2);
            return new OfferId(Convert.ToUInt64(s, 16));
        }

        public static bool TryParse(string s, out OfferId offerId)
        {
            try
            {
                offerId = OfferId.Parse(s);
                return true;
            }
            catch
            {
                offerId = new OfferId(0);
                return false;
            }
        }

        public TitleId TitleId
        {
            get
            {
                return (TitleId)(uint) (_value >> 32);
            }
        }
    }
}
