using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Billing
{
    // In this file we store any structures which may be shared between
    // XRLs. This makes it easier if we need to change structures.

    public class BasicContentInfo : XRLPayload
    {
        static ushort UserHasPurchased          = 0x0001;
        static ushort UserHasViewed             = 0x0002;
        static ushort IsUnrestricted            = 0x0004;
        static ushort IsRecentContent      = 0x0008;

        public BasicContentInfo()
        {
            ResponseFlags = 0;
        }

        public ulong OfferID;

        [WireInfo(MinSchemaVersion = "2.0")]
        public ulong PreviewOfferID;

        public ushort OfferNameLength;
        [WireInfo(SizeParam="OfferNameLength")]
        public string OfferName;
        public uint OfferType;
        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_ID_LEN)]
        public byte[] ContentId;
        
        [WireInfo(MinSchemaVersion = "2.0")]
        public uint LicenseMask;

        public uint TitleID;
        public uint TitleCategory;
        public ushort TitleNameLength;
        [WireInfo(SizeParam="TitleNameLength")]
        public string TitleName;
        public byte TierRequired;
        public ushort GameRating;
        public ushort ResponseFlags; // userHasPurchased, userHasViewed
        public uint PackageSize;
        public uint InstallSize;
        public int SellTextLength;
        [WireInfo(SizeParam="SellTextLength")]
        public string SellText;

        [WireInfo(MinSchemaVersion = "2.0")]
        public uint AssetID;

        [WireInfo(MinSchemaVersion = "2.0")]
        public uint PurchaseQuantity;

        public byte PricesLength;
        [WireInfo(SizeParam="PricesLength")]
        public OfferPrice[] Prices;
        
        public bool userHasPurchased
        {
            get
            {
                return IsFlagSet(UserHasPurchased, ResponseFlags);
            }
            set
            {
                SetFlag(UserHasPurchased, value, ref ResponseFlags);
            }
        }

        public bool userHasViewed
        {
            get
            {
                return IsFlagSet(UserHasViewed, ResponseFlags);
            }
            set
            {
                SetFlag(UserHasViewed, value, ref ResponseFlags);
            }
        }

        public bool isUnrestricted
        {
            get
            {
                return IsFlagSet(IsUnrestricted, ResponseFlags);
            }
            set
            {
                SetFlag(IsUnrestricted, value, ref ResponseFlags);
            }
        }

        public bool isRecentContent
        {
            get
            {
                return IsFlagSet(IsRecentContent, ResponseFlags);
            }
            set
            {
                SetFlag(IsRecentContent, value, ref ResponseFlags);
            }
        }
    }


    public class OfferPrice : XRLPayload
    {
        public uint PaymentType;
        public byte TaxType;
        public int WholePrice;
        public int FractionalPrice;
        public ushort PriceTextLength;
        [WireInfo(SizeParam="PriceTextLength")]
        public string PriceText;
    }


    public class BasicSubscriptionInfo : XRLPayload
    {
        static ushort UserIsSubscribed          = 0x0001;
        static ushort UserHasCancelled          = 0x0002;

        
        public BasicSubscriptionInfo()
        {
            ResponseFlags = 0;
        }


        public ulong OfferID;
        public ushort OfferNameLength;
        [WireInfo(SizeParam="OfferNameLength")]
        public string OfferName;
        public uint OfferType;
        public byte RelationType;
        public byte ConvertMode;
        public ushort InstanceIDLength;
        [WireInfo(SizeParam="InstanceIDLength")]
        public string InstanceID;
        public uint TitleID;
        public uint TitleCategory;
        public ushort TitleNameLength;
        [WireInfo(SizeParam="TitleNameLength")]
        public string TitleName;
        public ushort GameRating;
        public byte Duration;
        public byte Frequency;
        public byte TierProvided;
        public byte TierRequired;
        public int SellTextLength;
        [WireInfo(SizeParam="SellTextLength")]
        public string SellText;
        public ulong RelatedOfferID;
        public ushort ResponseFlags; // userIsSubscribed | userHasCancelled

        public byte PricesLength;
        [WireInfo(SizeParam="PricesLength")]
        public OfferPrice [] Prices;

        public bool userIsSubscribed
        {
            get
            {
                return IsFlagSet(UserIsSubscribed, ResponseFlags);
            }
            set
            {
                SetFlag(UserIsSubscribed, value, ref ResponseFlags);
            }
        }

        public bool userHasCancelled
        {
            get
            {
                return IsFlagSet(UserHasCancelled, ResponseFlags);
            }
            set
            {
                SetFlag(UserHasCancelled, value, ref ResponseFlags);
            }
        }
    }  


    public class Asset : WireData
    {
        public uint AssetID;
        public int Quantity;	// signed quantity, may be negative during Consume

        public Asset()
        {
            AssetID = uint.MaxValue;
            Quantity = int.MinValue;
        }

        public Asset(uint assetID, int q)
        {
            AssetID = assetID;
            Quantity = q;
        }

        public Asset Clone()
        {
            Asset newAsset = new Asset();
            newAsset.AssetID = this.AssetID;
            newAsset.Quantity = this.Quantity;
            return newAsset;
        }
    }

    public class XRLBasicContentHistoryInfo : XRLPayload
    {
        static ushort IsAcquirable              = 0x0001;
        static ushort IsUnrestricted            = 0x0002;

        public XRLBasicContentHistoryInfo()
        {
            ResponseFlags = 0;
        }

        public ulong OfferID;

        public ushort OfferNameLength;
        [WireInfo(SizeParam="OfferNameLength")]
        public string OfferName;
        public uint OfferType;

        public uint TitleID;
        public ushort TitleNameLength;
        [WireInfo(SizeParam="TitleNameLength")]
        public string TitleName;
        public ushort ResponseFlags; // isAcquirable, isUnrestricted

        public XRLWMID wmid; // WMIS Guid/Type structure (movie/tv episode/tv season) 
        
        [WireInfo(MinSchemaVersion = "3.0")]
        public bool licenseAcknowledged;
        [WireInfo(MinSchemaVersion = "3.0")]
        public DateTime licenseExpiration;
        [WireInfo(MinSchemaVersion = "3.0")]
        public bool licensedOnMachine;

        public bool isAcquirable
        {
            get
            {
                return IsFlagSet(IsAcquirable, ResponseFlags);
            }
            set
            {
                SetFlag(IsAcquirable, value, ref ResponseFlags);
            }
        }

        public bool isUnrestricted
        {
            get
            {
                return IsFlagSet(IsUnrestricted, ResponseFlags);
            }
            set
            {
                SetFlag(IsUnrestricted, value, ref ResponseFlags);
            }
        }
    }

    public class GeoSourceData
    {
        public uint Result = 0;
        public bool UserGeoExempt = false;
        public byte Country = 103;
        public ushort Language = 1;
        public string IpAddress = "65.52.241.145";    // US ip address
        public bool OfferGeoPolicyFlag = false;
        public bool NpdbGeoEnabled = true;
        public bool NpdbAllowAccessOnNulls = true;
        public bool NpdbAllowAccessOnExceptions = true;
        //public bool VideoPreview = false;

        public override string ToString()
        {
            StringBuilder msg = new StringBuilder();
            msg.Append("GeoSourceData details:\n");
            msg.Append("\tResult = " + Result);
            msg.Append("\n\tUserGeoExempt = " + UserGeoExempt);
            msg.Append("\n\tCountry = " + Country);
            msg.Append("\n\tLanguage = " + Language);
            msg.Append("\n\tIPAddress = " + IpAddress);
            msg.Append("\n\tOfferGeoPolicyFlag = " + OfferGeoPolicyFlag);
            msg.Append("\n\tNpdbGeoEnabled = " + NpdbGeoEnabled);
            msg.Append("\n\tNpdbAllowAccessOnNulls = " + NpdbAllowAccessOnNulls);
            msg.Append("\n\tNpdbAllowAccessOnExceptions = " + NpdbAllowAccessOnExceptions);
            //msg.Append("\n\tVideoPreview = " + VideoPreview);

            return msg.ToString();
        }

        public static uint GetIpAddressUInt(string ipAddress)
        {
            // handle the ip address
            IPAddress ip = IPAddress.Parse(ipAddress);
            byte[] addrBytes = ip.GetAddressBytes();
            //int addr = (addrBytes[0] << 24) | (addrBytes[1] << 16) | (addrBytes[2] << 8) | addrBytes[3];
            uint addr =
                ((uint)addrBytes[3] << 24) |
                ((uint)addrBytes[2] << 16) |
                ((uint)addrBytes[1] << 8) |
                ((uint)addrBytes[0] << 0);

            return addr;
        }

        public static List<GeoSourceData> GetGeoSourceData(string[] sourceArray)
        {
            string delimiter = "|";
            List<GeoSourceData> sourceList = new List<GeoSourceData>();

            foreach (string line in sourceArray)
            {
                string[] lines = line.Split(delimiter.ToCharArray());
                GeoSourceData source = new GeoSourceData();
                int i = 0;
                source.Result = Convert.ToUInt32(lines[i++]);
                source.UserGeoExempt = Convert.ToBoolean(Convert.ToInt32((lines[i++])));
                source.Country = Convert.ToByte(lines[i++]);
                source.IpAddress = (lines[i++]);
                source.OfferGeoPolicyFlag = Convert.ToBoolean(Convert.ToInt32((lines[i++])));
                source.NpdbGeoEnabled = Convert.ToBoolean(Convert.ToInt32((lines[i++])));
                source.NpdbAllowAccessOnNulls = Convert.ToBoolean(Convert.ToInt32((lines[i++])));
                source.NpdbAllowAccessOnExceptions = Convert.ToBoolean(Convert.ToInt32((lines[i++])));
                //source.VideoPreview = Convert.ToBoolean(Convert.ToInt32((lines[i++])));

                sourceList.Add(source);
            }
            return sourceList;
        }
    }

}
