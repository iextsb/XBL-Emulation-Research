using System;


using xonline.common.service;


namespace xonline.common.protocol
{
    public enum OfferCatalogTypeEnum
    {
        Unknown     = 0,
        Xbox        = 1,
        Ems         = 2
    }

    public class AutoupdReferralRequest : XRLObject2
    {
        public ulong  machinePuid;
        public uint   titleId;
        public uint   baseVersion; // Base version (Dash only)

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xbos/AutoupdReferral.ashx"; }
        }
    }

    public class ReferralLocation : WireData
    {
        public ushort rank;

        public ushort xrlLength;

        [WireInfo(SizeParam="xrlLength", NullTerminate=true)]
        public string xrl;            // XRL to update package
    }

    public class AutoupdReferralResponse : XRLObject2
    {
        public ushort flags;          // Flags

        public ushort locationCount;  // Number of XRLs

        public uint   packageSize;    // Wire size of package

        public uint   installSize;    // Accurate install size

        public uint   titleVersion;   // Update version

        [WireInfo(ArraySize=16)]
        public byte[] symKey;         // Symmetric key

        [WireInfo(ArraySize=284)]
        public byte[] pubKey;         // Public key

        [WireInfo(SizeParam="locationCount")]
        public ReferralLocation[] locations;
    }

    public class ContentAvailableRequest : XRLObject2
    {
        public uint titleId =0;

        public int esrbRating =0;

        public uint bitFilter =0;

        public DateTime lastChangedDate = DateTime.UtcNow;

        public byte countryId = 0;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xbos/ContentAvailable.ashx"; }
        }
    }

    public class ContentReferralRequest : XRLObject2
    {
        public ulong machinePuid;
        public ulong userPuid0;
        public ulong userPuid1;
        public ulong userPuid2;
        public ulong userPuid3;
        public uint  titleId;
        public ulong offerId;
        public uint  esrbRating;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xbos/ContentReferral.ashx"; }
        }
    }

    public class ContentReferralResponse : XRLObject2
    {
        public ushort flags;          // Flags

        public ushort locationCount;  // Number of XRLs

        public uint   packageSize;    // Wire size of package

        public uint   installSize;    // Accurate install size

        public uint   bitFlags;       // Package bit flags

        [WireInfo(ArraySize=16)]
        public byte[] symKey;         // Symmetric key

        [WireInfo(ArraySize=284)]
        public byte[] pubKey;         // Public key

        [WireInfo(SizeParam="locationCount")]
        public ReferralLocation[] locations;
    }

    public class OfferingCancelRequest : XRLObject2
    {
        public ulong userPuid;

        public ulong offerId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xbos/OfferingCancel.ashx"; }
        }
    }

    public class OfferingDetailsRequest : XRLObject2
    {
        public ulong userPuid;

        public ulong machinePuid;

        public uint titleId;

        public ulong offerId;

        public int descriptionIndex;

        [WireInfo(Min=XOn.XONLINE_LANGUAGE_MIN, Max=XOn.XONLINE_LANGUAGE_MAX)]
        public ushort languageId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xbos/OfferingDetails.ashx"; }
        }
    }

    public class OfferingDetailsResponse : XRLObject2
    {
        public uint   instanceCount;

        public uint   wholePart;

        public byte   fractionalPart;

        public byte   currencyFormat;

        [WireInfo(ArraySize=3)]
        public string isoCode;

        public uint   offeringDetails;

        public uint   detailsBlobLength;

        [WireInfo(SizeParam="detailsBlobLength")]
        public byte[] detailsBlob;
    }

    public class OfferingDetailsNoUserRequest : XRLObject2
    {
        public byte countryId;

        public ulong machinePuid;

        public uint titleId;

        public ulong offerId;

        public int descriptionIndex;

        [WireInfo(Min=XOn.XONLINE_LANGUAGE_MIN, Max=XOn.XONLINE_LANGUAGE_MAX)]
        public ushort languageId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xbos/OfferingDetailsNoUser.ashx"; }
        }
    }

    public class OfferingEnumerateRequest : XRLObject2
    {
        public ulong       userPuid;

        public uint        titleId;

        public uint        clientBufferSize;

        public int         esrbRating;

        public DateTime    lastChangedDate = DateTime.UtcNow;

        public uint        offerType;

        public uint        bitFilter;

        public int         descriptionIndex;

        public ushort      startingIndex;

        public ushort      maxResults;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xbos/OfferingEnumerate.ashx"; }
        }
    }

    public class OfferingEnumerateRecord : XRLObject2
    {
        public short  recordSize;

        public short  recordIndex;

        public ulong  offerId;

        public int    offerType;

        public int    bitFlags;

        public int    packageSize;

        public int    installSize;

        public DateTime activationDate;

        public int    esrbRating;

        public short  offerFlags;

        public int    titleSpecificDataSize;

        public int    titleSpecificDataOffset;

        [WireInfo(SizeParam="titleSpecificDataSize")]
        public byte[] enumBlob;
    }

    public class OfferingEnumerateResponse : XRLObject2
    {
        public short    recordCount;

        public short    flags;

        public DateTime lastChangedDate;

        [WireInfo(SizeParam="recordCount")]
        public OfferingEnumerateRecord[] records;
    }

    public class OfferingPurchaseRequest : XRLObject2
    {
        public ulong userPuid;

        public ulong machinePuid;

        public uint  titleId;

        public ulong offerId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xbos/OfferingPurchase.ashx"; }
        }
    }

    [WireInfo(MaxSchemaVersion="4.9")]
    public class ContentUpdateAccessTimesRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public uint titleID;

        [WireInfo(HexString=true)]
        public uint titleCategories;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeContentUpdateAccessTimes.ashx";
            }
        }
    }

    public class ContentEnumerateRequest : XRLObject2WithFlags
    {
        static byte UserPlayedGameFilter        = 0x01;
        static byte UserHasPurchasedFilter      = 0x02;
        static byte NewContentOnlyFilter        = 0x04;
        static byte MatchRequiredTierFilter     = 0x08;

        [WireInfo(HexString = true)]
        public ulong userPuid;

        public byte countryID;

        public ushort languageID;

        [WireInfo(HexString=true)]
        public ushort gameRating;

        [WireInfo(HexString=true)]
        public uint offerType; // content, points bundle, gamertag, etc

        [WireInfo(HexString=true)]
        public uint paymentType; // credit card, token, points, etc

        public byte tierRequired;

        [WireInfo(HexString=true)]
        public uint titleID;

        [WireInfo(HexString=true)]
        public uint titleCategories;

        [WireInfo(HexString=true)]
        public byte requestFlags; // userPlayedGameFilter, userHasPurchasedFilter

        [WireInfo(Min=0, Max=65535)]
        public int startingIndex;

        [WireInfo(Min=0, Max=65535)]
        public int maxResults;

        public int genreID = 0;

        public bool userPlayedGameFilter
        {
            get
            {
                return IsFlagSet(UserPlayedGameFilter, requestFlags);
            }
            set
            {
                SetFlag(UserPlayedGameFilter, value, ref requestFlags);
            }
        }

        public bool userHasPurchasedFilter
        {
            get
            {
                return IsFlagSet(UserHasPurchasedFilter, requestFlags);
            }
            set
            {
                SetFlag(UserHasPurchasedFilter, value, ref requestFlags);
            }
        }

        public bool newContentOnlyFilter
        {
            get
            {
                return IsFlagSet(NewContentOnlyFilter, requestFlags);
            }
            set
            {
                SetFlag(NewContentOnlyFilter, value, ref requestFlags);
            }
        }

        public bool matchRequiredTierFilter
        {
            get
            {
                return IsFlagSet(MatchRequiredTierFilter, requestFlags);
            }
            set
            {
                SetFlag(MatchRequiredTierFilter, value, ref requestFlags);
            }
        }

        public override string Xrl
        {
            get
            {
                return "/xbos/XeContentEnumerate2.ashx";
            }
        }
    }

    public class OfferPrice : WireData
    {
        public uint paymentType;

        public byte taxType;

        public int wholePrice;

        public int fractionalPrice;

        public ushort priceTextLength;

        [WireInfo(SizeParam="priceTextLength", NullTerminate=true)]
        public string priceText;
      }

    public class GamertagContentInfo : XRLObject2
    {
        public Guid offerID;

        public ushort offerNameLength;

        [WireInfo(SizeParam = "offerNameLength", NullTerminate = true)]
        public string offerName;

        public uint offerType;

        public int sellTextLength;

        [WireInfo(SizeParam = "sellTextLength", NullTerminate = true)]
        public string sellText;

        // NOTE: this parameter is not serialized to the wire.  it is only used for internal calculation.
        [WireInfo(Serialize = false)]
        public System.DateTime maxStartDate;

        public byte pricesLength;

        [WireInfo(SizeParam = "pricesLength")]
        public OfferPrice[] prices;

    }

    public class BasicContentInfo : XRLObject2WithFlags
    {
        static ushort UserHasPurchased          = 0x0001;
        static ushort UserHasViewed             = 0x0002;
        static ushort IsUnrestricted            = 0x0004;
        static ushort IsRecentContent           = 0x0008;

        public BasicContentInfo()
        {
            responseFlags = 0;
        }

        public ulong offerID;

        [WireInfo(MinSchemaVersion="2.0")]
        public ulong previewOfferID;

        public ushort offerNameLength;

        [WireInfo(SizeParam="offerNameLength", NullTerminate=true)]
        public string offerName;

        public uint offerType;

        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_ID_LEN)]
        public byte[] contentId;

        [WireInfo(MinSchemaVersion="2.0")]
        public uint licenseMask;

        public uint titleID;

        public uint titleCategory;

        public ushort titleNameLength;

        [WireInfo(SizeParam="titleNameLength", NullTerminate=true)]
        public string titleName;

        public byte tierRequired;

        public ushort gameRating;

        public ushort responseFlags; // userHasPurchased, userHasViewed, isUnrestricted

        public uint packageSize;

        public uint installSize;

        public int sellTextLength;

        [WireInfo(SizeParam="sellTextLength", NullTerminate=true)]
        public string sellText;

        [WireInfo(MinSchemaVersion="2.0")]
        public uint assetID;

        [WireInfo(MinSchemaVersion="2.0")]
        public uint purchaseQuantity;

        public byte pricesLength;

        // NOTE: this parameter is not serialized to the wire.  it is only used for internal calculation.
        [WireInfo(Serialize=false)]
        public System.DateTime maxStartDate;

        [WireInfo(SizeParam="pricesLength")]
        public OfferPrice [] prices;

        public bool userHasPurchased
        {
            get
            {
                return IsFlagSet(UserHasPurchased, responseFlags);
            }
            set
            {
                SetFlag(UserHasPurchased, value, ref responseFlags);
            }
        }

        public bool userHasViewed
        {
            get
            {
                return IsFlagSet(UserHasViewed, responseFlags);
            }
            set
            {
                SetFlag(UserHasViewed, value, ref responseFlags);
            }
        }

        public bool isUnrestricted
        {
            get
            {
                return IsFlagSet(IsUnrestricted, responseFlags);
            }
            set
            {
                SetFlag(IsUnrestricted, value, ref responseFlags);
            }
        }

        public bool isRecentContent
        {
            get
            {
                return IsFlagSet(IsRecentContent, responseFlags);
            }
            set
            {
                SetFlag(IsRecentContent, value, ref responseFlags);
            }
        }
    }

    public class GamertagEnumerateResult : XRLObject2
    {
        public ushort offersReturned;

        [WireInfo(SizeParam = "offersReturned")]
        public GamertagContentInfo[] infos;

        public uint offersTotal;
    }

    public class ContentEnumerateResponse : XRLObject2, IMeasurable
    {
        public ushort offersReturned;

        [WireInfo(SizeParam="offersReturned")]
        public BasicContentInfo [] infos;

        public uint offersTotal;

        uint IMeasurable.GetSize()
        {
            uint size = 6;

            for (uint iInfo = 0; iInfo < offersReturned; iInfo++)
            {
                size += 90;
                size += infos[iInfo].offerNameLength;
                size += (uint)infos[iInfo].sellTextLength;
                size += infos[iInfo].titleNameLength;

                for (uint iPrice = 0; iPrice < infos[iInfo].pricesLength; iPrice++)
                {
                    size += 15;
                    size += infos[iInfo].prices[iPrice].priceTextLength;
                }
            }

            return size;
        }

        public ContentEnumerateResponse Copy()
        {
            ContentEnumerateResponse copy = new ContentEnumerateResponse();

            copy.offersReturned = offersReturned;
            copy.offersTotal = offersTotal;

            copy.infos = new BasicContentInfo[infos.Length];
            for (uint iInfo = 0; iInfo < infos.Length; iInfo++)
            {
                copy.infos[iInfo] = new BasicContentInfo();

                copy.infos[iInfo].offerID = infos[iInfo].offerID;
                copy.infos[iInfo].previewOfferID = infos[iInfo].previewOfferID;
                copy.infos[iInfo].offerNameLength = infos[iInfo].offerNameLength;
                copy.infos[iInfo].offerName = infos[iInfo].offerName;
                copy.infos[iInfo].offerType = infos[iInfo].offerType;
                copy.infos[iInfo].contentId = infos[iInfo].contentId;
                copy.infos[iInfo].licenseMask = infos[iInfo].licenseMask;
                copy.infos[iInfo].titleID = infos[iInfo].titleID;
                copy.infos[iInfo].titleCategory = infos[iInfo].titleCategory;
                copy.infos[iInfo].titleNameLength = infos[iInfo].titleNameLength;
                copy.infos[iInfo].titleName = infos[iInfo].titleName;
                copy.infos[iInfo].tierRequired = infos[iInfo].tierRequired;
                copy.infos[iInfo].gameRating = infos[iInfo].gameRating;
                copy.infos[iInfo].responseFlags = infos[iInfo].responseFlags;
                copy.infos[iInfo].packageSize = infos[iInfo].packageSize;
                copy.infos[iInfo].installSize = infos[iInfo].installSize;
                copy.infos[iInfo].sellTextLength = infos[iInfo].sellTextLength;
                copy.infos[iInfo].sellText = infos[iInfo].sellText;
                copy.infos[iInfo].assetID = infos[iInfo].assetID;
                copy.infos[iInfo].purchaseQuantity = infos[iInfo].purchaseQuantity;
                copy.infos[iInfo].pricesLength = infos[iInfo].pricesLength;
                copy.infos[iInfo].maxStartDate = infos[iInfo].maxStartDate;

                copy.infos[iInfo].prices = new OfferPrice[infos[iInfo].prices.Length];
                for (uint iPrice =0; iPrice < infos[iInfo].prices.Length; iPrice++)
                {
                    copy.infos[iInfo].prices[iPrice] = new OfferPrice();

                    copy.infos[iInfo].prices[iPrice].paymentType = infos[iInfo].prices[iPrice].paymentType;
                    copy.infos[iInfo].prices[iPrice].taxType = infos[iInfo].prices[iPrice].taxType;
                    copy.infos[iInfo].prices[iPrice].wholePrice = infos[iInfo].prices[iPrice].wholePrice;
                    copy.infos[iInfo].prices[iPrice].fractionalPrice = infos[iInfo].prices[iPrice].fractionalPrice;
                    copy.infos[iInfo].prices[iPrice].priceTextLength = infos[iInfo].prices[iPrice].priceTextLength;
                    copy.infos[iInfo].prices[iPrice].priceText = infos[iInfo].prices[iPrice].priceText;
                }
            }

            return copy;
        }
    }

    public class ContentDetailsRequest : XRLObject2
    {
        public ulong userPuid;

        public byte countryID;

        public ushort languageID;

        [WireInfo(MinSchemaVersion="2.0")]
        public ushort offers;        // count of offers

        [WireInfo(HexString=true, SizeParam="offers", MinSchemaVersion="2.0")]
        public ulong [] offerIDs;

        [WireInfo(HexString=true, MaxSchemaVersion="1.0")]
        public ulong offerID;

        [WireInfo(HexString=true)]
        public uint paymentType;    // credit card, token, points, etc

        public byte tierRequired;

        [WireInfo(HexString=true)]
        public byte ratingSystem;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeContentDetails.ashx";
            }
        }
    }

    public class ContentDetailsResponse : XRLObject2
    {
        [WireInfo(MinSchemaVersion="2.0")]
        public ushort offersReturned;

        [WireInfo(SizeParam="offersReturned", MinSchemaVersion="2.0")]
        public BasicContentInfo [] infos;

        [WireInfo(MaxSchemaVersion="1.0")]
        public BasicContentInfo basicInfo;
    }

    public class SubscriptionEnumerateRequest : XRLObject2WithFlags
    {
        static ushort QueryForNew                      = 0x0001;
        static ushort QueryForRenewals                 = 0x0002;
        static ushort QueryForCurrent                  = 0x0004;
        static ushort QueryForExpired                  = 0x0008;
        static ushort QueryForSuspended                = 0x0010;

        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public byte userTier;

        public byte countryID;

        public ushort languageID;

        [WireInfo(HexString=true)]
        public ushort gameRating;

        [WireInfo(HexString=true)]
        public uint offerType; // live, game, 24-hour, add-on

        [WireInfo(HexString=true)]
        public uint paymentType; // credit card, token, points, etc

        [WireInfo(HexString=true)]
        public uint titleID;

        [WireInfo(HexString=true)]
        public uint titleCategories;

        [WireInfo(HexString=true)]
        public ushort requestFlags; // queryForEquivalent, queryForUpgrades, queryForDowngrades

        [WireInfo(Min=0, Max=65535)]
        public int startingIndex;

        [WireInfo(Min=0, Max=65535)]
        public int maxResults;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeSubscriptionEnumerate.ashx";
            }
        }

        public bool queryForNew
        {
            get
            {
                return IsFlagSet(QueryForNew, requestFlags);
            }
            set
            {
                SetFlag(QueryForNew, value, ref requestFlags);
            }
        }

        public bool queryForRenewals
        {
            get
            {
                return IsFlagSet(QueryForRenewals, requestFlags);
            }
            set
            {
                SetFlag(QueryForRenewals, value, ref requestFlags);
            }
        }

        public bool queryForCurrent
        {
            get
            {
                return IsFlagSet(QueryForCurrent, requestFlags);
            }
            set
            {
                SetFlag(QueryForCurrent, value, ref requestFlags);
            }
        }

        public bool queryForExpired
        {
            get
            {
                return IsFlagSet(QueryForExpired, requestFlags);
            }
            set
            {
                SetFlag(QueryForExpired, value, ref requestFlags);
            }
        }

        public bool queryForSuspended
        {
            get
            {
                return IsFlagSet(QueryForSuspended, requestFlags);
            }
            set
            {
                SetFlag(QueryForSuspended, value, ref requestFlags);
            }
        }
    }

    public class BasicSubscriptionInfo : XRLObject2WithFlags
    {
        static ushort UserIsSubscribed          = 0x0001;
        static ushort UserHasCancelled          = 0x0002;

        public BasicSubscriptionInfo()
        {
            responseFlags = 0;
        }

        public ulong offerID;

        public ushort offerNameLength;

        [WireInfo(SizeParam="offerNameLength", NullTerminate=true)]
        public string offerName;

        public uint offerType;

        public byte relationType;

        public byte convertMode;

        public ushort instanceIDLength;

        [WireInfo(SizeParam="instanceIDLength", NullTerminate=true)]
        public string instanceID;

        public uint titleID;

        public uint titleCategory;

        public ushort titleNameLength;

        [WireInfo(SizeParam="titleNameLength", NullTerminate=true)]
        public string titleName;

        public ushort gameRating;

        public byte duration;

        public byte frequency;

        public byte tierProvided;

        public byte tierRequired;

        public int sellTextLength;

        [WireInfo(SizeParam="sellTextLength", NullTerminate=true)]
        public string sellText;

        public ulong relatedOfferID;

        public ushort responseFlags; // userIsSubscribed | userHasCancelled

        public byte pricesLength;

        [WireInfo(SizeParam="pricesLength")]
        public OfferPrice [] prices;

        [WireInfo(Serialize=false)]
        public int subscriptionStatusID;

        public bool userIsSubscribed
        {
            get
            {
                return IsFlagSet(UserIsSubscribed, responseFlags);
            }
            set
            {
                SetFlag(UserIsSubscribed, value, ref responseFlags);
            }
        }

        public bool userHasCancelled
        {
            get
            {
                return IsFlagSet(UserHasCancelled, responseFlags);
            }
            set
            {
                SetFlag(UserHasCancelled, value, ref responseFlags);
            }
        }
    }


    public class SubscriptionEnumerateResponse : XRLObject2
    {
        public ushort offersReturned;

        [WireInfo(SizeParam="offersReturned")]
        public BasicSubscriptionInfo [] infos;

        public int offersTotal;
    }

    public class SubscriptionDetailsRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public byte countryID;

        [WireInfo(Min=XOn.XONLINE_LANGUAGE_MIN, Max=XOn.XONLINE_LANGUAGE_MAX)]
        public ushort languageID;

        [WireInfo(HexString=true)]
        public ulong offerID;

        [WireInfo(HexString=true)]
        public uint paymentType; // credit card, token, points, etc

        public byte tierRequired;

        [WireInfo(HexString=true)]
        public byte ratingSystem;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeSubscriptionDetails.ashx";
            }
        }
    }

    public class SubscriptionDetailsResponse : XRLObject2
    {
        public BasicSubscriptionInfo basicInfo;
    }

    [WireInfo(MaxSchemaVersion="4.9")]
    public class XeContentAvailableRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public byte countryID;

        public byte tierRequired;

        [WireInfo(HexString=true)]
        public uint titleID;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeContentAvailable.ashx";
            }
        }
    }

    public class XeContentAvailableResponse : XRLObject2
    {
        public byte newOffersLength = 32;

        [WireInfo(SizeParam="newOffersLength")]
        public uint [] newOffers;

        public byte totalOffersLength = 32;

        [WireInfo(SizeParam="totalOffersLength")]
        public uint [] totalOffers;
    }


    public class OfferExpectedPrice : XRLObject2
    {
        public Guid offerId;

        public uint expectedPrice;
    }

    [WireInfo(MaxSchemaVersion="4.9")]
    public class PurchaseOffersRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public ulong machinePuid;

        public uint offersLength;

        [WireInfo(SizeParam="offersLength")]
        public OfferExpectedPrice [] offers;

        [WireInfo(HexString=true)]
        public uint paymentType;

        public ushort paymentInstrumentIDLength;

        [WireInfo(SizeParam="paymentInstrumentIDLength")]
        public string paymentInstrumentID;

        public ushort billingTokenLength;

        [WireInfo(SizeParam="billingTokenLength")]
        public string billingToken;

        [WireInfo(MinSchemaVersion="3.3")]
        public uint storeId = 1;

        public override string Xrl
        {
            get
            {
                return "/xbos/PurchaseOffers.ashx";
            }
        }
    }

    public class OfferMediaTypeExpectedPrice : XRLObject2
    {
        public Guid offerId;

        public int mediaTypeId;

        public uint expectedPriceWhole;

        [WireInfo(MinSchemaVersion="5.2", Min=0, Max=99)]
        public uint expectedPriceFractional;
    }

    public class PurchaseMediaOffersRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public ulong machinePuid;

        public uint offersLength;

        [WireInfo(SizeParam="offersLength")]
        public OfferMediaTypeExpectedPrice [] offers;

        [WireInfo(HexString=true)]
        public uint paymentType;

        public ushort paymentInstrumentIDLength;

        [WireInfo(SizeParam="paymentInstrumentIDLength")]
        public string paymentInstrumentID;

        public ushort billingTokenLength;

        [WireInfo(SizeParam="billingTokenLength")]
        public string billingToken;

        [WireInfo(MinSchemaVersion="3.3")]
        public uint storeId = 1;

        [WireInfo(MinSchemaVersion = "6.4")]
        public SubscriptionPurchaseInfo subscriptionPurchaseInfo=null;

        [WireInfo(MinSchemaVersion="6.9")]
        public Guid trackingGuid = Guid.Empty;

        public override string Xrl
        {
            get
            {
                return "/xbos/PurchaseMediaOffers.ashx";
            }
        }
    }

    public class SubscriptionPurchaseInfo : XRLObject2
    {
        [WireInfo(MinSchemaVersion = "6.4")]
        public uint subscriptionTimeExtendedInMonths = 0;
    }

    public class XeOfferPurchaseRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public byte countryID;

        public ushort languageID;

        public byte tier;

        public ulong machinePuid;

        [WireInfo(MinSchemaVersion="2.0")]
        public uint offerIDLength;

        [WireInfo(SizeParam="offerIDLength", HexString=true, MinSchemaVersion="2.0")]
        public ulong [] offerIDs;

        [WireInfo(MaxSchemaVersion="1.0")]
        public ulong offerID;

        [WireInfo(HexString=true)]
        public uint paymentType;

        public ushort paymentInstrumentIDLength;

        [WireInfo(SizeParam="paymentInstrumentIDLength")]
        public string paymentInstrumentID;

        public ushort billingTokenLength;

        [WireInfo(SizeParam="billingTokenLength")]
        public string billingToken;

        [WireInfo(MinSchemaVersion="3.2")]
        public ushort encryptedPasswordLength; // for wholesale providers

        [WireInfo(SizeParam="encryptedPasswordLength", MinSchemaVersion="3.2")]
        public string encryptedPassword;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeOfferPurchase.ashx";
            }
        }
    }

    public class XeOfferPurchaseGamertagRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public byte countryID;

        public ushort languageID;

        public byte tier;

        public ulong machinePuid;

        [WireInfo(HexString=true)]
        public ulong offerID;

        [WireInfo(HexString=true)]
        public uint paymentType;

        public ushort billingTokenLength;

        [WireInfo(SizeParam="billingTokenLength")]
        public string billingToken;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeOfferPurchaseGamertag.ashx";
            }
        }
    }

    public class XeOfferPurchaseGamertagResponse : XRLObject2
    {
        public byte newKeyLength;

        [WireInfo(SizeParam="newKeyLength")]
        public byte [] newKey;
    }

    public class MusicItem : XRLObject2
    {
        public ushort mnetIDLength;

        [WireInfo(SizeParam="mnetIDLength")]
        public string mnetID;

        public uint componentType;

        public ushort artistNameLength;

        [WireInfo(SizeParam="artistNameLength")]
        public string artistName;

        public ushort titleFieldLength;

        [WireInfo(SizeParam="titleFieldLength")]
        public string titleField;

        public int retailPriceInPoints;

        public decimal retailPriceInCurrency;

        public decimal wholesalePriceInCurrency;
    }

    public class XeOfferPurchaseMusicRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public ushort ipAddressLength;

        [WireInfo(SizeParam="ipAddressLength")]
        public string ipAddress;

        public ushort externalOrderIDLength;

        [WireInfo(SizeParam="externalOrderIDLength")]
        public string externalOrderID;

        public ushort itemCount;

        [WireInfo(SizeParam="itemCount")]
        public MusicItem [] items;

        [WireInfo(HexString=true)]
        public uint paymentType;

        public ushort paymentInstrumentIDLength;

        [WireInfo(SizeParam="paymentInstrumentIDLength")]
        public string paymentInstrumentID;

        public ushort billingTokenLength;

        [WireInfo(SizeParam="billingTokenLength")]
        public string billingToken;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeOfferPurchaseMusic.ashx";
            }
        }
    }

    public class PointsPurchaseQuery : XRLObject2
    {
        public ushort purchaseType; // DMPPurchaseType

        public ushort orderIDType; // DMPOrderIDType

        public ushort orderIDLength;

        [WireInfo(SizeParam="orderIDLength")]
        public string orderID;
    }

    public class XeGetPointsPurchaseStatusRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public ushort queryCount;

        [WireInfo(SizeParam="queryCount")]
        public PointsPurchaseQuery [] queries;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeGetPointsPurchaseStatus.ashx";
            }
        }
    }

    public class PointsPurchaseStatus : XRLObject2
    {
        public ushort orderIDLength;

        [WireInfo(SizeParam="orderIDLength")]
        public string orderID;

        public int status; // DMPTransacionStatus
    }

    public class XeGetPointsPurchaseStatusResponse : XRLObject2
    {
        public ushort statusCount;

        [WireInfo(SizeParam="statusCount")]
        public PointsPurchaseStatus [] statuses;
    }

    public class WMID : XRLObject2
    {
        public ushort wmidLength;

        [WireInfo(SizeParam="wmidLength")]
        public string wmid;

        public uint videoType;
    }


    public class XRLObject2WithFlags : XRLObject2
    {
        public static void SetFlag(byte flag, bool set, ref byte value)
        {
            if (set == true)
                value = (byte) (value | flag);
            else
                value = (byte) (value & ~flag);
        }

        public static void SetFlag(ushort flag, bool set, ref ushort value)
        {
            if (set == true)
                value = (ushort) (value | flag);
            else
                value = (ushort) (value & ~flag);
        }

        public static bool IsFlagSet(byte flag, byte value)
        {
            return ((flag & value) == flag);
        }

        public static bool IsFlagSet(ushort flag, ushort value)
        {
            return ((flag & value) == flag);
        }
    }

    //
    // banner of the day protocol
    //

    public enum BannerListLevel : byte
    {
        BannerOnly = 1,
        HotList = 2
    }

    [WireInfo(MaxSchemaVersion="4.9")]
    public class BannerListRequest : XRLObject2
    {
        public ulong userPuid;
        public uint langId;
        public byte level;
        public int  startingIndex;
        public int  maxResults;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeBannerGetList.ashx";
            }
        }
    }

    public enum BannerType : byte
    {
        Min = 0,
        Live_Blade_Billboard = 0,
        Live_Blade_Marketplace = 1,
        Marketplace_Storefront = 2,
        V1_Marketplace_Demos_and_Game_Videos = 3,
        V1_Marketplace_Games = 4,
        V1_Marketplace_Themes_and_Gamer_Pictures = 5,
        Games_Blade_Arcade_Banner = 6,
        V1_Marketplace_Arcade = 7,
        V1_Marketplace_Game_Demos = 8,
        V1_Marketplace_Trailers_and_Game_Videos = 9,
        V1_Marketplace_Gamer_Pictures = 10,
        V1_Marketplace_Media_and_Entertainment = 11,
        MediaMarketplace_Video_Main_Large = 12,
        MediaMarketplace_Video_Main_Small = 13,
        MediaMarketplace_Video_Movies_Main = 14,
        MediaMarketplace_Video_TV_Main = 15,
        MediaMarketplace_Video_Music_Videos_Main = 16,
        MediaMarketplace_Video_Viral_Main_Top = 17,
        MediaMarketplace_Video_Viral_Main_Middle = 18,
        MediaMarketpalce_Video_Viral_Main_Bottom = 19,
        V2_Marketplace_Demos_and_Game_Videos = 20,
        V2_Marketplace_Games = 21,
        V2_Marketplace_Themes_and_Gamer_Pictures = 22,
        V2_Marketplace_Arcade = 23,
        V2_Marketplace_Game_Demos = 24,
        V2_Marketplace_Trailers_and_Game_Videos = 25,
        V2_Marketplace_Gamer_Pictures = 26,
        V2_Marketplace_Media_and_Entertainment = 27,
        V2_Marketplace_Game_Trailers = 28,
        V2_Marketplace_Gaming_Community = 29,
        V2_Marketplace_Game_Tips_and_Support_Videos = 30,
        // Added in Spring 2007
        V2_Games_Blade_Title_Promo = 31,
        V2_Marketplace_Games_Small = 32,
        V2_Marketplace_Game_Arcade_Small = 33,
        V2_Marketplace_GameDemos_Small = 34,
        V2_Marketplace_ThemesGamerPic_Small = 35,
        V2_Marketplace_Video_GameVideo_US_Small = 36,
        V2_Marketplace_Video_GameVideo_US_Large = 37,
        V2_Marketplace_Video_NonUS_Small = 38,
        V2_Marketplace_Video_GameVideo_NonUS_Small = 39,
        // Added in Fall 2007
        XBLA = 40,
        Games_Blade_Featured_Title = 41,
        Feature_Item_Flag_Slot = 42,
        Free_TV = 43,
        Games_on_Demand_Small = 44,
        Games_on_Demand_Large = 45,
        V3_Featured_Items_1 = 46,
        V3_Featured_Items_2 = 47,
        V3_Featured_Items_3 = 48,
        V3_Featured_Items_4 = 49,
        V3_Featured_Items_5 = 50,
        V3_Featured_Items_6 = 51,
        V3_Featured_Items_7 = 52,
        V3_Featured_Items_8 = 53,
        V3_Featured_Items_9 = 54,
        V3_Featured_Items_10 = 55,
        Games_Lib_Featured_BDE = 56,
        Game_AddOns_Small = 57,
        Game_AddOns_Large = 58,
        Game_Related_Downloads_small = 59,
        Game_Related_Downloads_large = 60,
        New_Arrivals = 61,
        Billboard_Games_Blade = 62,
        Billboard_Media_Blade = 63,
        Marketplace_top_level_slot_A = 64,
        Marketplace_top_level_slot_B = 65,
        Marketplace_top_level_slot_C = 66,
        BDE_Parking = 67,
        // Begin Future Slots
        Future_slot_A = 68,
        Future_slot_B = 69,
        Future_slot_C = 70,
        Future_slot_D = 71,
        Future_slot_E = 72,
        Future_slot_F = 73,
        Future_slot_G = 74,
        Future_slot_H = 75,
        // End Future Slots
        Max,
    }

    public class XOnlineString : WireData
    {
        public ushort len;
        [WireInfo(SizeParam="len")]
        public string str;
    }

    public class BannerBaseListEntry : WireData
    {
        public byte bannerType;
        public bool isMyGame;  // whether banner shows on personalized pages
        public ushort width;
        public ushort height;
        public XOnlineString path = new XOnlineString();
    }

    public class BannerHotListEntry : BannerBaseListEntry
    {
        public uint titleId;
        public XOnlineString titleName = new XOnlineString();
        public ulong offerId;
        public XOnlineString offerName = new XOnlineString();
        public OfferPrice price;
        public DateTime dateApproved;
    }

    public class BannerListResponse : XRLObject2
    {
        public DateTime expires;   // how long can the list be cached by client
        public int cultureId;

        public ushort bannerCountTotal = 0;
        public ushort bannerCount = 0;
        [WireInfo(SizeParam="bannerCount")]
        public BannerBaseListEntry[] bannerList = null;  // can be BannerHotListEntry[]
    }

    public class BannerHotListResponse : XRLObject2
    {
        public DateTime expires;   // how long can the list be cached by client
        public int cultureId;

        public ushort bannerCountTotal = 0;
        public ushort bannerCount = 0;
        [WireInfo(SizeParam="bannerCount")]
        public BannerHotListEntry[] hotList = null;
    }


    [WireInfo(MaxSchemaVersion="4.9")]
    public class XeGetTitleDetailsRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public uint titleId;

        public byte countryId;

        [WireInfo(Min=XOn.XONLINE_LANGUAGE_MIN, Max=XOn.XONLINE_LANGUAGE_MAX)]
        public ushort languageId;

        public byte tierRequired;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeGetTitleDetails.ashx";
            }
        }
    }

    public class XeGetTitleDetailsResponse : XRLObject2, IMeasurable
    {
        [WireInfo(HexString=true)]
        public ushort gameRating;

        public ushort titleLength;
        [WireInfo(SizeParam="titleLength")]
        public string title;

        public ushort sellTextLength;
        [WireInfo(SizeParam="sellTextLength")]
        public string sellText;

        public ushort developerLength;
        [WireInfo(SizeParam="developerLength")]
        public string developer;

        public ushort publisherLength;
        [WireInfo(SizeParam="publisherLength")]
        public string publisher;

        public ushort genreLength;
        [WireInfo(SizeParam="genreLength")]
        public string genre;

        public bool subscriptionContent;
        public bool themeContent;
        public bool demoContent;
        public bool trailerContent;
        public bool played;

        uint IMeasurable.GetSize()
        {
            uint size = 12 + 5;

            size += (uint) (titleLength + sellTextLength + developerLength + publisherLength + genreLength);

            return size;
        }
    }

    [WireInfo(MaxSchemaVersion="4.9")]
    public class XeEnumerateTitlesByFilterRequest : XRLObject2WithFlags
    {
        static ushort QueryForNew                      = 0x0001;
        static ushort QueryForPlayed                 = 0x0002;

        [WireInfo(HexString=true)]
        public ulong userPuid;

        public byte countryId;

        [WireInfo(Min=XOn.XONLINE_LANGUAGE_MIN, Max=XOn.XONLINE_LANGUAGE_MAX)]
        public ushort languageId;

        public uint startIndex;
        public uint maxCount;

        [WireInfo(HexString=true)]
        public ushort gameRating;

        public byte tierRequired;
        public int genreId = 0;

        public uint offerType = 0;

        [WireInfo(HexString=true)]
        public ushort requestFlags; // new content filter, games played filter

        public override string Xrl
        {
            get
            {
                return "/xbos/XeEnumerateTitlesByFilter.ashx";
            }
        }

        public bool gamesWithNewContentFilter
        {
            get
            {
                return IsFlagSet(QueryForNew, requestFlags);
            }
            set
            {
                SetFlag(QueryForNew, value, ref requestFlags);
            }
        }

        public bool gamesPlayedFilter
        {
            get
            {
                return IsFlagSet(QueryForPlayed, requestFlags);
            }
            set
            {
                SetFlag(QueryForPlayed, value, ref requestFlags);
            }
        }
    }

    public class XeEnumerateTitlesByFilterResponse : XRLObject2, IMeasurable
    {
        public uint titlesReturned = 0;

        [WireInfo(SizeParam="titlesReturned")]
        public EnumeratedTitleInfo [] titles;

        public uint totalTitleCount = 0;

        uint IMeasurable.GetSize()
        {
            uint size = 8;

            for (uint iTitle = 0; iTitle < titlesReturned; iTitle++)
            {
                size += 16;
                size += titles[iTitle].titleNameLength;
            }

            return size;
        }
    }

    public class EnumeratedTitleInfo : XRLObject2
    {
        public ushort titleNameLength;
        [WireInfo(SizeParam="titleNameLength")]
        public string titleName;

        public uint titleId;

        public bool played;

        public uint purchasedContentCount;
        public uint totalContentCount;
        public bool newContentExists;
    }

    [WireInfo(MaxSchemaVersion="4.9")]
    public class XeEnumerateGenresRequest : XRLObject2
    {
        public byte countryId;

        [WireInfo(Min=XOn.XONLINE_LANGUAGE_MIN, Max=XOn.XONLINE_LANGUAGE_MAX)]
        public ushort languageId;

        public uint startIndex;
        public uint maxCount;

        [WireInfo(HexString=true)]
        public ushort gameRating;

        public byte tierRequired;
        public uint offerType = 0;
        public int parentGenreId = 0;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeEnumerateGenres.ashx";
            }
        }
    }

    public class XeEnumerateGenresResponse : XRLObject2
    {
        public ushort genresReturned = 0;

        [WireInfo(SizeParam="genresReturned")]
        public EnumeratedGenreInfo [] genres;

        public uint totalGenreCount = 0;
    }

    public class EnumeratedGenreInfo : XRLObject2
    {
        public int genreId = 0;

        public ushort localizedGenreLength = 0;

        [WireInfo(SizeParam="localizedGenreLength")]
        public string localizedGenreName = "";
    }


    [WireInfo(MaxSchemaVersion = "4.9")]
    public class XeContentReferralRequest : XRLObject2
    {
        public ulong userId;

        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_ID_LEN)]
        public byte[] contentId;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeContentReferral.ashx";
            }
        }
    }

    public class XeContentReferralLocation : XRLObject2
    {
        public ushort rank;

        [WireInfo(Min=1, Max=XOn.XONLINE_CONTENT_XRL_MAX_LEN)]
        public ushort xrlLength;

        [WireInfo(SizeParam="xrlLength", NullTerminate=true)]
        public string xrl;
    }

    public class XeContentReferralResponse : XRLObject2
    {
        public uint packageSize;

        public uint installSize;

        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_SYMMETRIC_KEY_LEN)]
        public byte[] symKey;

        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_PUBLIC_KEY_LEN)]
        public byte[] pubKey;

        [WireInfo(Min=1, Max=XOn.XONLINE_CONTENT_LOCATIONS_MAX_COUNT)]
        public ushort locationsCount;

        [WireInfo(SizeParam="locationsCount")]
        public XeContentReferralLocation[] locations;
    }


    public class FindMediaInstanceUrlsRequest : XRLObject2
    {
        [WireInfo(Min=1, Max=20)]
        public uint mediaInstanceIdCount;

        [WireInfo(SizeParam="mediaInstanceIdCount")]
        public Guid[] mediaInstanceIds;

        public override string Xrl
        {
            get
            {
                return "/xbos/FindMediaInstanceUrls.ashx";
            }
        }
    }

    public class GetMediaLicenseRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong userPuid;

        public Guid offerId;

        public uint mediaInstanceIdCount;

        [WireInfo(SizeParam = "mediaInstanceIdCount")]
        public Guid[] mediaInstanceIds;

        public uint clientInfoLength;
        [WireInfo(SizeParam = "clientInfoLength")]
        public string clientInfo;

        public override string Xrl { get { return "/xbos/GetMediaLicense.ashx"; } }
    }

    public class GetMediaLicenseResponse : XRLObject2
    {
        public HResult resultCode;

        public Guid offerId;

        public uint mediaInstanceIdCount;

        [WireInfo(SizeParam = "mediaInstanceIdCount")]
        public Guid[] mediaInstanceIds;

        public uint licenseLength;

        [WireInfo(SizeParam = "licenseLength")]
        public string license;
    }

    public enum MediaUrlType : int
    {
        Video               = 1,
        VideoChapter        = 2,    // unsupported by XBOX client
        SAMI                = 3,
        Image               = 4,
        Music               = 5,
        GameContent         = 6,
        App                 = 7
    }

    public class TypedMediaUrl : WireData
    {
        public int type;

        [WireInfo(Min=1, Max=500)]
        public uint length;

        [WireInfo(SizeParam="length", NullTerminate=true)]
        public string url;
    }

    public class MediaInstanceUrl : WireData
    {
        [WireInfo(MinSchemaVersion = "4.1")]
        public Guid mediaId;

        public Guid mediaInstanceId;

        [WireInfo(MinSchemaVersion = "4.4")]
        public ulong packageSize;

        [WireInfo(MinSchemaVersion = "4.4")]
        public ulong installSize;

        [WireInfo(MinSchemaVersion = "4.4", ArraySize=(int)XOn.XONLINE_CONTENT_SYMMETRIC_KEY_LEN)]
        public byte[] symKey;

        [WireInfo(MinSchemaVersion = "4.4", ArraySize=(int)XOn.XONLINE_CONTENT_PUBLIC_KEY_LEN)]
        public byte[] pubKey;

        [WireInfo(MinSchemaVersion = "5.1")] // New in Summer 2009
        public uint packageType;

        [WireInfo(Max=10)]
        public uint fileCount;

        [WireInfo(SizeParam="fileCount")]
        public TypedMediaUrl[] urls;
    }

    public class FindMediaInstanceUrlsResponse : XRLObject2
    {
        public uint mediaInstanceIdCount;

        [WireInfo(SizeParam="mediaInstanceIdCount")]
        public MediaInstanceUrl[] mediaInstanceUrls;
    }


    public class XeContentRefreshLicenseRequest : XRLObject2
    {
        public UInt64 userId;

        public UInt64 machineId;

        [WireInfo(Min=1, Max=XOn.XONLINE_CONTENT_LICENSE_MAX_LEN)]
        public UInt16 licenseLength;

        [WireInfo(SizeParam="licenseLength")]
        public byte[] license;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeContentRefreshLicense.ashx";
            }
        }
    }

    public class XeContentRefreshLicenseResponse : XRLObject2
    {
        [WireInfo(Min=1, Max=XOn.XONLINE_CONTENT_LICENSE_MAX_LEN)]
        public UInt16 licenseLength;

        [WireInfo(SizeParam="licenseLength")]
        public byte[] license;
    }

    public class GetTitleActivationListRequest : XRLObject2
    {
        public const uint SIGNATUREFORMAT_LITTLE_ENDIAN = 0;
        public const uint SIGNATUREFORMAT_BIG_ENDIAN    = 1;

        // machinePuid or consoleId?
        [WireInfo(HexString=true)]
        public UInt64 machineId;

        [WireInfo(ArraySize=(int)XOn.XONLINE_MAX_LOGON_USERS, HexString=true)]
        public UInt64[] userIds;

        [WireInfo(HexString=true)]
        public UInt32 nonce;

        [WireInfo(HexString=true)]
        public UInt32 requestedTitleId;

        [WireInfo(Min=0, Max=1)]
        public UInt32 signatureFormat;

        public override string Xrl
        {
            get
            {
                return "/xbos/GetTitleActivationList.ashx";
            }
        }
    }

    public class GetTitleActivationListResponse : XRLObject2
    {
        [WireInfo(ArraySize=(int)XOn.TITLE_ACTIVATION_LIST_SIGNATURE_SIZE)]
        public byte[] signature;

        // Everything below here (the body) is signed

        [WireInfo(HexString=true)]
        public UInt64 machineId;

        [WireInfo(ArraySize=(int)XOn.XONLINE_MAX_LOGON_USERS, HexString=true)]
        public UInt64[] userIds;

        [WireInfo(HexString=true)]
        public UInt32 nonce;

        [WireInfo(Min=0, Max=XOn.TITLE_ACTIVATION_LIST_MAX_LEN)]
        public UInt32 titlesLength;

        [WireInfo(SizeParam="titlesLength")]
        public TitleLicenseInfo[] titles;

        // Not part of protocol...

        public uint GetBodySize()
        {
            return
                + 8
                + (XOn.XONLINE_MAX_LOGON_USERS * 8)
                + 4
                + 4
                + (titlesLength * 8);
        }

    }

    public class TitleLicenseInfo : WireData
    {
        public const uint LicenseFlags_GrantedUser1   = 0x01;
        public const uint LicenseFlags_GrantedUser2   = 0x02;
        public const uint LicenseFlags_GrantedUser3   = 0x04;
        public const uint LicenseFlags_GrantedUser4   = 0x08;
        public const uint LicenseFlags_GrantedMachine = 0x10;

        [WireInfo(HexString=true)]
        public UInt32 titleId;

        [WireInfo(HexString=true)]
        public UInt32 licenseFlags;
    }

    public class XeOfferingVerifyTokenRequest : XRLObject2
    {
        public byte countryId;

        public ushort voucherLength;

        [WireInfo(SizeParam="voucherLength")]
        public string voucher;

        [WireInfo(HexString=true, MinSchemaVersion="4.2")]
        public ulong userPuid = 0;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xbos/XeOfferingVerifyToken.ashx"; }
        }
    }

    public class XeOfferingVerifyTokenResponse : XRLObject2
    {
        public ulong offerId;

        public uint offerTypeId;
    }

    public class XeVerifyTokenRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public ushort billingTokenLength;

        [WireInfo(SizeParam="billingTokenLength")]
        public string billingToken;

        public uint storeId = 1;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeVerifyToken.ashx";
            }
        }
    }

    public class XeXboxOfferInfo : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong offerId;

        public uint offerTypeId;
    }

    public class XeEmsOfferInfo : XRLObject2
    {
        public Guid offerId;

        public Guid mediaId;

        public uint mediaType;
    }

    public class XeVerifyTokenResponse : XRLObject2
    {
        public ushort offerCatalogType;

        public XeXboxOfferInfo xboxOfferInfo = null;

        public XeEmsOfferInfo emsOfferInfo = null;
    }

    public class XeGetRevocationListRequest : XRLObject2
    {
        [WireInfo(ArraySize=(int)XOn.REVOCATION_LIST_CLIENT_NONCE_SIZE)]
        public byte[] clientNonce;

        public override string Xrl
        {
            get { return "/xbos/GetRevocationList.ashx"; }
        }
    }

    public class XeGetRevocationListReply : XRLObject2
    {
        [WireInfo(ArraySize=(int)XOn.REVOCATION_LIST_SIGNATURE_SIZE)]
        public byte[] signature;

        [WireInfo(ArraySize=(int)XOn.REVOCATION_LIST_SERVER_NONCE_SIZE)]
        public byte[] serverNonce;

        [WireInfo(Max=XOn.REVOCATION_LIST_MAX_ENTRIES)]
        public uint numListEntries;

        [WireInfo(SizeParam="numListEntries")]
        public RevocationListEntry[] entries;
    }

    public class RevocationListEntry : XRLObject2
    {
        [WireInfo(ArraySize=(int)XOn.REVOCATION_LIST_ENTRY_DIGEST_SIZE)]
        public byte[] digest;
    }


    public class Asset : WireData
    {
        public uint     assetID;

        public int      quantity;        // signed quantity, may be negative during Consume
    }

    public class AssetEnumerateRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong    userPuid;

        [WireInfo(HexString=true)]
        public ulong    machinePuid;

        [WireInfo(HexString=true)]
        public uint     titleID;

        [WireInfo(MinSchemaVersion = "6.9")]
        public bool signAssets = true;

        public uint     flags;          // unused

        public ushort   startingIndex;

        public ushort   maxResults;

        public override string Xrl
        {
            get
            {
                return "/xbos/AssetEnumerate.ashx";
            }
        }
    }

    // Signable asset structure.
    public class AssetPackage : WireData
    {
        public DateTime  dtAssets;

        public uint     cAssets;

        public uint     cTotalAssets;

        [WireInfo(SizeParam="cAssets")]
        public Asset[]  assets;
    }

    public class AssetEnumerateResponse : XRLObject2
    {
        public const int ASSET_SIGNATURE_SIZE = 256;

        [WireInfo(ArraySize=ASSET_SIGNATURE_SIZE)]
        public byte[]   signature;

        public AssetPackage package;
    }

    public class AssetConsumeRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong    userPuid;

        [WireInfo(HexString=true)]
        public ulong    machinePuid;

        [WireInfo(HexString=true)]
        public uint     titleID;

        [WireInfo(MinSchemaVersion = "6.9")]
        public Guid trackingGuid;

        public uint     cAssets;

        [WireInfo(SizeParam="cAssets")]
        public Asset []  assets;

        public override string Xrl
        {
            get
            {
                return "/xbos/AssetConsume.ashx";
            }
        }
    }

    public class AssetConsumeResponse : XRLObject2
    {

    }

    public class XeWmdrmCreateCertificateRequest : XRLObject2
    {
        public const int DEVICE_PUBLIC_KEY_LEN = 40;

        [WireInfo(Min=0, Max=0)]
        public uint flags;

        [WireInfo(ArraySize=DEVICE_PUBLIC_KEY_LEN)]
        public byte[] devicePublicKey;

        public override string Xrl
        {
            get
            {
                return "/xbos/XeWmdrmCreateCertificate.ashx";
            }
        }
    }

    public class XeWmdrmCreateCertificateReply : XRLObject2
    {
        public const int DEVICE_CERTIFICATE_BLOCK_MAX_COUNT = 2;

        [WireInfo(Min=1, Max=DEVICE_CERTIFICATE_BLOCK_MAX_COUNT)]
        public ushort certBlockCount;

        [WireInfo(SizeParam="certBlockCount")]
        public XeGenericBlock[] certBlocks;
    }

    [WireInfo(MaxSchemaVersion="4.9")]
    public class ContentHistoryEnumerateRequest : XRLObject2WithFlags
    {
        static byte QueryForIsAcquirable = 0x0001;

        [WireInfo(HexString=true)]
        public ulong userPuid; // user's live XUID making the request

        [WireInfo(MinSchemaVersion = "3.0")]
        public ulong machinePuid;

        public byte countryID; // live Country

        public ushort languageID; // live Language

        [WireInfo(HexString=true)]
        public uint offerType; // content OfferTypes, or SyncCastWMIS

        [WireInfo(HexString=true)]
        public byte requestFlags; // isAcquirableOnlyFilter

        public int startingIndex;

        public int maxResults;

        public bool isAcquirableOnlyFilter
        {
            get
            {
                return IsFlagSet(QueryForIsAcquirable, requestFlags);
            }
            set
            {
                SetFlag(QueryForIsAcquirable, value, ref requestFlags);
            }
        }

        public override string Xrl
        {
            get
            {
                return "/xbos/XeContentHistoryEnumerate.ashx";
            }
        }
    }

    public class ContentHistoryEnumerateResponse : XRLObject2
    {
        public ushort offersReturned;

        [WireInfo(SizeParam="offersReturned")]
        public BasicContentHistoryInfo [] infos;

        public uint offersTotal;
    }

    public class BasicContentHistoryInfo : XRLObject2WithFlags
    {
        static ushort IsAcquirable = 0x0001;
        static ushort IsUnrestricted = 0x0002;

        public BasicContentHistoryInfo()
        {
            responseFlags = 0;
        }

        public ulong offerID; // OfferID for Xbox-LIVE true/full Offers

        public ushort offerNameLength;

        [WireInfo(SizeParam="offerNameLength", NullTerminate=true)]
        public string offerName; // Text-Name for the above offerID

        public uint offerType; // content OfferTypes, or SyncCastWMIS

        public uint titleID; // primary TitleID that the Offer belongs to

        public ushort titleNameLength;

        [WireInfo(SizeParam="titleNameLength", NullTerminate=true)]
        public string titleName; // Text-Name for above titleID

        public ushort responseFlags; // isAcquirable, isUnrestricted

        public WMID wmid; // WMIS Guid/Type structure (movie/tv episode/tv season)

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
                return IsFlagSet(IsAcquirable, responseFlags);
            }
            set
            {
                SetFlag(IsAcquirable, value, ref responseFlags);
            }
        }

        public bool isUnrestricted
        {
            get
            {
                return IsFlagSet(IsUnrestricted, responseFlags);
            }
            set
            {
                SetFlag(IsUnrestricted, value, ref responseFlags);
            }
        }
    }

    public class InGameOfferPrice : WireData
    {
        public uint paymentType;

        public int price;

        public ushort priceTextLength;

        [WireInfo(SizeParam="priceTextLength", NullTerminate=true)]
        public string priceText;
    }

    public class InGameContentInfo : XRLObject2WithFlags
    {
        static ushort UserHasPurchased          = 0x0001;
        static ushort IsAcquirable              = 0x0002;
        static ushort IsUnrestricted            = 0x0004;
        static ushort IsUnrated                 = 0x0008;

        public InGameContentInfo()
        {
            responseFlags = 0;
        }

        public ulong offerID;

        public ushort offerNameLength;

        [WireInfo(SizeParam="offerNameLength", NullTerminate=true)]
        public string offerName;

        public uint offerType;

        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_ID_LEN)]
        public byte[] contentId;

        public uint licenseMask;

        public uint titleID;

        public uint titleCategory;

        public ushort titleNameLength;

        [WireInfo(SizeParam="titleNameLength", NullTerminate=true)]
        public string titleName;

        public byte tierRequired;

        public ushort emsGameRating;

        public ushort responseFlags; // userHasPurchased, IsAcquirable, isUnrestricted

        public uint packageSize;

        public uint installSize;

        public int sellTextLength;

        [WireInfo(SizeParam="sellTextLength", NullTerminate=true)]
        public string sellText;

        public uint assetID;

        public uint purchaseQuantity;

        public byte pricesLength;

        // NOTE: this parameter is not serialized to the wire.  it is only used for internal calculation.
        [WireInfo(Serialize=false)]
        public System.DateTime maxStartDate;

        // NOTE: this parameter is not serialized to the wire.  it is only used for internal calculation.
        [WireInfo(Serialize=false)]
        public System.Guid emsOfferId;

        [WireInfo(SizeParam="pricesLength")]
        public InGameOfferPrice [] prices;

        public bool userHasPurchased
        {
            get
            {
                return IsFlagSet(UserHasPurchased, responseFlags);
            }
            set
            {
                SetFlag(UserHasPurchased, value, ref responseFlags);
            }
        }

        public bool isAcquirable
        {
            get
            {
                return IsFlagSet(IsAcquirable, responseFlags);
            }
            set
            {
                SetFlag(IsAcquirable, value, ref responseFlags);
            }
        }

        public bool isUnrestricted
        {
            get
            {
                return IsFlagSet(IsUnrestricted, responseFlags);
            }
            set
            {
                SetFlag(IsUnrestricted, value, ref responseFlags);
            }
        }

        public bool isUnrated
        {
            get
            {
                return IsFlagSet(IsUnrated, responseFlags);
            }
            set
            {
                SetFlag(IsUnrated, value, ref responseFlags);
            }
        }
    }



    public class InGameContentEnumerateRequest : XRLObject2WithFlags
    {
        static byte HideUnratedContentFilter    = 0x01;

        [WireInfo(HexString = true)]
        public ulong userPuid;

        [WireInfo(HexString = true)]
        public ulong machinePuid;

        public byte countryID;

        public ushort liveLanguageID;

        [WireInfo(HexString=true)]
        public ushort emsGameRating;

        [WireInfo(HexString=true)]
        public uint offerType; // content, points bundle, gamertag, etc

        public byte tierRequired;

        [WireInfo(HexString=true)]
        public uint titleID;

        [WireInfo(HexString=true)]
        public uint titleCategories;

        [WireInfo(HexString=true)]
        public byte requestFlags; // hideUnratedContentFilter

        [WireInfo(Min = 0, Max = 100, MinSchemaVersion = "5.1")]
        public ushort offerIdsLength;

        [WireInfo(SizeParam = "offerIdsLength", MinSchemaVersion = "5.1")]
        public ulong[] offerIDs;

        [WireInfo(HexString=true, MinSchemaVersion = "5.5")]
        public uint avatarBodyTypes;  // Avatar Body Types

        [WireInfo(Min=0, Max=65535)]
        public int startingIndex;

        [WireInfo(Min=0, Max=65535)]
        public int maxResults;

        public bool hideUnratedContentFilter
        {
            get
            {
                return IsFlagSet(HideUnratedContentFilter, requestFlags);
            }
            set
            {
                SetFlag(HideUnratedContentFilter, value, ref requestFlags);
            }
        }

        public override string Xrl
        {
            get
            {
                return "/xbos/InGameContentEnumerate.ashx";
            }
        }
    }

    public class InGameContentEnumerateResponse : XRLObject2
    {
        public ushort offersReturned;

        [WireInfo(SizeParam="offersReturned")]
        public InGameContentInfo [] infos;

        public uint offersTotal;
    }
    public class InGameContentAvailableRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public byte countryID;

        public ushort liveLanguageID;

        public byte tierRequired;

        [WireInfo(HexString=true)]
        public uint titleID;

        public DateTime lastViewed = DateTime.UtcNow;

        [WireInfo(HexString=true, MinSchemaVersion = "5.5")]
        public uint avatarBodyTypes;  // Avatar Body Types

        public override string Xrl
        {
            get
            {
                return "/xbos/InGameContentAvailable.ashx";
            }
        }
    }

    public class InGameContentAvailableResponse : XRLObject2
    {
        public byte newOffersLength = 32;

        [WireInfo(SizeParam="newOffersLength")]
        public uint [] newOffers;

        public byte totalOffersLength = 32;

        [WireInfo(SizeParam="totalOffersLength")]
        public uint [] totalOffers;
    }

    /// <summary>
    /// Xrl request for Preview Product Purchase API
    /// </summary>
    public class PreviewProductPurchaseRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong userPuid;

        [WireInfo(HexString = true)]
        public ulong machinePuid;

        public uint offersLength;

        [WireInfo(SizeParam = "offersLength")]
        public OfferProductInfo[] offers;

        [WireInfo(HexString = true)]
        public uint paymentType;

        public ushort paymentInstrumentIDLength;

        [WireInfo(SizeParam = "paymentInstrumentIDLength")]
        public string paymentInstrumentID;

        public uint storeId = 1;

        [WireInfo(MinSchemaVersion = "6.6")]
        public ushort billingTokenLength=0;

        [WireInfo(SizeParam = "billingTokenLength", MinSchemaVersion = "6.6")]
        public string billingToken=string.Empty;

        public override string Xrl
        {
            get
            {
                return "/xbos/PreviewProductPurchase.ashx";
            }
        }
    }

    /// <summary>
    /// Offer Product Info class
    /// </summary>
    public class OfferProductInfo : XRLObject2
    {
        public Guid offerId;

        public int productTypeId;
    }

    public class PreviewProductPurchaseResponse : XRLObject2
    {
        public Guid offerId;

        public double offerPrice;

        public PreviewSubscriptionProductInfo previewSubscriptionInfo;

        public int taxTypeId;

        public override string Xrl
        {
            get
            {
                return "/xbos/PreviewProductPurchase.ashx";
            }
        }

    }

    public class PreviewSubscriptionProductInfo : XRLObject2
    {
        public Guid subscriptionId;

        public bool autoRenewal;

        public double nextChargeAmount;

        public DateTime nextChargeDate;

        public double netPrice;

        public double discount;

        public int timeExtendedinMonths;

        public Guid defaultRenewalOfferId = Guid.Empty;
    }

}



