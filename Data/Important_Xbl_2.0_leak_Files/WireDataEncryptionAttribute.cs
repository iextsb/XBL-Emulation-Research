using System;
using System.Runtime.InteropServices;

namespace xonline.core.wiredata
{
    // Attribute to place on classes to control encryption parameters

    [ComVisible(false)]
    [AttributeUsage(AttributeTargets.Class)]
    public class WireDataEncryptionAttribute : Attribute
    {
        private uint?  _version  = null;

        public static WireDataEncryptionAttribute None = new WireDataEncryptionAttribute();

        public String AsOfSchemaVersion
        {
            get { return VersionToString(_version); }
            set { _version = StringToVersion(value); }
        }

        public static uint? StringToVersion(String versionStr)
        {
            String[] split = versionStr.Split('.');
            if (split.Length != 2) throw new ArgumentException();
            return UInt32.Parse(split[0]) << 16 | UInt32.Parse(split[1]);
        }

        public static String VersionToString(uint? version)
        {
            return String.Format("{0}.{1}", ( version & 0xFFFF0000 ) >> 16, version & 0xFFFF);
        }
    }
}
