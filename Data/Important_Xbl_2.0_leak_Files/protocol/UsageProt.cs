using xonline.common.service;

namespace xonline.common.protocol
{
    public class UsageDefs
    {
        public const ushort USAGE_QUERY_BY_ATTRIBUTES_SORT_BY_DATE = 0xFFFF;

        public const ushort USAGE_SOURCE_XBOX = 1;
        public const ushort USAGE_SOURCE_ZUNE = 2;
        
        public const ushort USAGE_ATTRIBUTE_MIN = 1;
        public const ushort USAGE_ATTRIBUTE_PLAYCOUNT = 1;
        public const ushort USAGE_ATTRIBUTE_DOWNLOADCOUNT = 2;
        public const ushort USAGE_ATTRIBUTE_PURCHASECOUNT = 3;
        public const ushort USAGE_ATTRIBUTE_RATING = 4;
        public const ushort USAGE_ATTRIBUTE_STREAMCOUNT = 5;
        public const ushort USAGE_ATTRIBUTE_SENDCOUNT = 6;
        public const ushort USAGE_ATTRIBUTE_COMMENTCOUNT = 7;
        public const ushort USAGE_ATTRIBUTE_SKIPCOUNT = 8;
        public const ushort USAGE_ATTRIBUTE_AD_PLAYCOUNT = 9;
        public const ushort USAGE_ATTRIBUTE_PERCENTAGE_VIEWED = 10;
        public const ushort USAGE_ATTRIBUTE_MAX = 10;

        public static bool IsAggregateAttribute(ushort attribute)
        {
            switch (attribute)
            {
            case USAGE_ATTRIBUTE_PLAYCOUNT:
            case USAGE_ATTRIBUTE_DOWNLOADCOUNT:
            case USAGE_ATTRIBUTE_PURCHASECOUNT:
            case USAGE_ATTRIBUTE_STREAMCOUNT:
            case USAGE_ATTRIBUTE_SENDCOUNT:
            case USAGE_ATTRIBUTE_COMMENTCOUNT:
            case USAGE_ATTRIBUTE_SKIPCOUNT:
            case USAGE_ATTRIBUTE_AD_PLAYCOUNT:
                return true;
            default:
                return false;
            }
        }

        public static bool IsReplaceAttribute(ushort attribute)
        {
            switch (attribute)
            {
            case USAGE_ATTRIBUTE_RATING:
            case USAGE_ATTRIBUTE_PERCENTAGE_VIEWED:
                return true;
            default:
                return false;
            }
        }

        public static bool IsIntegerValueAttribute(ushort attribute)
        {
            switch (attribute)
            {
            case USAGE_ATTRIBUTE_PLAYCOUNT:
            case USAGE_ATTRIBUTE_DOWNLOADCOUNT:
            case USAGE_ATTRIBUTE_PURCHASECOUNT:
            case USAGE_ATTRIBUTE_STREAMCOUNT:
            case USAGE_ATTRIBUTE_SENDCOUNT:
            case USAGE_ATTRIBUTE_COMMENTCOUNT:
            case USAGE_ATTRIBUTE_SKIPCOUNT:
            case USAGE_ATTRIBUTE_RATING:
            case USAGE_ATTRIBUTE_AD_PLAYCOUNT:
            case USAGE_ATTRIBUTE_PERCENTAGE_VIEWED:
                return true;
            default:
                return false;            
            }
        }

        public static bool IsBinaryValueAttribute(ushort attribute)
        {
            switch (attribute)
            {
            default:
                return false;
            }
        }
    }

    public class UsageStoreRequest : XRLObject2
    {
        public uint XMLSize;

        [WireInfo(SizeParam="XMLSize")]
        public string XML;

        public override string Xrl
        {
            get
            {
                return "/xstats/usagestore.ashx";
            }
        }
    }

    public class UsageStoreResponse : XRLObject2
    {
        public HResult hr;
    }

/*
    public class UsageQueryByAttributes : XRLObject2
    {
        public ulong userID;
        public ushort numAttributes;
        public ushort iSortAttribute; 
        public uint offsetResults;
        public uint maxResults;

        [WireInfo(SizeParam="numAttributes")]
        public int[] attributes;

        public string GetXRL()
        {
            return "/xstats/usagequerybyattributes.ashx";
        }
    }

    public class UsageQueryByAttributesResponse : XRLObject2
    {
        public HResult hr;
        public uint numResults;

        [WireInfo(SizeParam="numResults")]
        public UsageQueryByAttributesResponseData[] results;
    }

    public class UsageQueryByAttributesResponseData : WireData
    {
        public byte[] mediaInstanceId;
        public ushort numAttributes;

        [WireInfo(SizeParam="numAttributes")]
        public UsageAttributeData[] attributes;
    }

    public class UsageAttributeData : WireData
    {
        public ushort attributeId;
        public int attributeIntData;

        public uint attributeBinarySize;

        [WireInfo(SizeParam="attributeBinarySize")]
        public byte[] attributeBinaryData;
    }
*/
}
