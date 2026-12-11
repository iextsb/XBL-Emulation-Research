using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public enum XLASTPropertyType : uint
    {
        Integer = 1,
        LongInteger,
        LongFloat,
        String,
        Float,
        DateTime = 7
    }

    public partial class XLASTFactory
    {
        private const uint RATING_PROPERTY_ID = 0x20000001;
        private const uint RANK_PROPERTY_ID = 0x10008001;
        private const uint GAMERNAME_PROPERTY_ID = 0x40008002;
        private const uint GAMER_ZONE_PROPERTY_ID = 0x10008101;
        private const uint GAMER_COUNTRY_PROPERTY_ID = 0x10008102;
        private const uint LANGUAGE_PROPERTY_ID = 0x10008103;
        private const uint GAMER_RATING_PROPERTY_ID = 0x50008104;
        private const uint GAMER_MU_PROPERTY_ID = 0x30008105;
        private const uint GAMER_SIGMA_PROPERTY_ID = 0x30008106;
        private const uint GAMER_PUID_PROPERTY_ID = 0x20008107;
        private const uint AFFILIATE_VALUE_PROPERTY_ID = 0x20008108;
        private const uint GAMER_HOSTNAME_PROPERTY_ID = 0x40008109;
        private const uint PLATFORM_TYPE_PROPERTY_ID = 0x10008201;
        private const uint PLATFORM_LOCK_PROPERTY_ID = 0x10008202;

        public void AddProperties(XboxLiveSubmissionProject xlast, int count)
        {
            for (int i = 1; i <= count; i++)
            {
                XLASTPropertyType type = GetRandomPropertyType();
                AddProperty(xlast, type);
            }
        }

        public string AddProperty(XboxLiveSubmissionProject xlast, XLASTPropertyType propertyType)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            string newId;
            uint id = ((uint)propertyType << 28) | xlast.GameConfigProject.Properties.nextId;
            string name = "Property" + xlast.GameConfigProject.Properties.nextId.ToString("d3");
            ushort stringId = AddString(xlast, name + " string");
            newId = AddProperty(xlast, id, stringId, propertyType, name);

            return newId;
        }

        public string AddProperty(XboxLiveSubmissionProject xlast, uint id, ushort stringId, XLASTPropertyType propertyType, string friendlyName)
        {
            Property newProperty = new Property();

            newProperty.clsid = PropertyCLSID;
            newProperty.id = "0x" + id.ToString("X8");
            newProperty.stringId = stringId;
            newProperty.friendlyName = friendlyName;
            switch (propertyType)
            {
                case XLASTPropertyType.DateTime:
                    newProperty.dataSize = 8;
                    newProperty.Format.year = true;
                    newProperty.Format.month = true;
                    newProperty.Format.day = true;
                    newProperty.Format.hours = true;
                    newProperty.Format.minutes = true;
                    newProperty.Format.seconds = true;
                    newProperty.Format.milliseconds = true;
                    break;
                case XLASTPropertyType.Float:
                    newProperty.dataSize = 4;
                    newProperty.Format.decimals = 2;
                    break;
                case XLASTPropertyType.Integer:
                    newProperty.dataSize = 4;
                    newProperty.Format.hours = false;
                    newProperty.Format.minutes = false;
                    newProperty.Format.seconds = false;
                    newProperty.Format.milliseconds = false;
                    break;
                case XLASTPropertyType.LongFloat:
                    newProperty.dataSize = 8;
                    newProperty.Format.decimals = 2;
                    break;
                case XLASTPropertyType.LongInteger:
                    newProperty.dataSize = 8;
                    newProperty.Format.hours = false;
                    newProperty.Format.minutes = false;
                    newProperty.Format.seconds = false;
                    newProperty.Format.milliseconds = false;
                    break;
                case XLASTPropertyType.String:
                    newProperty.dataSize = 0;
                    break;
            }
            xlast.GameConfigProject.Properties.Add(newProperty);
            xlast.GameConfigProject.Properties.nextId++;

            return newProperty.id;
        }

        private void CreateProperties(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.Properties.clsid = PropertiesCLSID;
            xlast.GameConfigProject.Properties.nextId = 1;

            AddProperty(xlast, RANK_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_RANK, XLASTPropertyType.Integer, "RANK");
            AddProperty(xlast, GAMERNAME_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_GAMERNAME, XLASTPropertyType.String, "GAMERNAME");
            AddProperty(xlast, GAMER_ZONE_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_GAMER_ZONE, XLASTPropertyType.Integer, "GAMERZONE");
            AddProperty(xlast, GAMER_COUNTRY_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_GAMER_COUNTRY, XLASTPropertyType.Integer, "GAMERCOUNTRY");
            AddProperty(xlast, LANGUAGE_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_LANGUAGE, XLASTPropertyType.Integer, "LANGUAGE");
            AddProperty(xlast, GAMER_RATING_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_GAMER_RATING, XLASTPropertyType.Float, "GAMERRATING");
            AddProperty(xlast, GAMER_MU_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_GAMER_MU, XLASTPropertyType.LongFloat, "GAMERMU");
            AddProperty(xlast, GAMER_SIGMA_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_GAMER_SIGMA, XLASTPropertyType.LongFloat, "GAMERSIGMA");
            AddProperty(xlast, GAMER_PUID_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_GAMER_PUID, XLASTPropertyType.LongInteger, "GAMERPUID");
            AddProperty(xlast, AFFILIATE_VALUE_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_AFFILIATE_VALUE, XLASTPropertyType.LongInteger, "AFFILIATEVALUE");
            AddProperty(xlast, GAMER_HOSTNAME_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_GAMER_HOSTNAME, XLASTPropertyType.String, "GAMERHOSTNAME");
            AddProperty(xlast, PLATFORM_TYPE_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_PLATFORM_TYPE, XLASTPropertyType.String, "PLATFORMTYPE");
            AddProperty(xlast, PLATFORM_LOCK_PROPERTY_ID, (ushort)XLASTDefaultString.X_STRINGID_PLATFORM_LOCK, XLASTPropertyType.String, "PLATFORMLOCK");

            // We need to add a well-known long int property to be used as the rating column in leaderboards
            AddProperty(xlast, RATING_PROPERTY_ID, AddString(xlast, "Rating"), XLASTPropertyType.LongInteger, "Rating");
        }

        private XLASTPropertyType GetRandomPropertyType()
        {
            int val;
            do
            {
                // There is no property ID 6 and string properties (ID 4) are not allowed by users.
                val = _rnd.Next((int)XLASTPropertyType.Integer, (int)XLASTPropertyType.DateTime + 1);
            } while (val == 4 || val == 6);

            return (XLASTPropertyType)val;
        }
    }
}
