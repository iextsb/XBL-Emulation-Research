using System;
using System.Collections;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.LiveService.Billing.License;
using ServerTestFramework.LiveService.Billing.WebService2;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Billing
{
    [Flags]
    public enum PaymentTypeEnum : uint
    {
        CreditCard = 0x00000001,
        Token      = 0x00000002,
        Points     = 0x00000004,
        Wholesale  = 0x00000008,
        Untrusted   = 0x00010000,
        All = CreditCard | Token | Points | Wholesale,
        NoTokens = All & ~Token,
    };

    public enum TierEnum : uint
    {
        NewUser = 0,
        Silver = 3,
        Gold = 6,
        FamilyGold = 9,
        All = 15     // for test only
    };

    public enum StoreEnum : uint
    {
        Xbox = 1,
        Zune = 2,
        PC = 3,
        Zest = 4,
        Mobile = 5
    }

    [Flags]
    public enum OfferingTypeEnum : uint
    {
        Subscription            = 0x00000001,
        Content                 = 0x00000002,
        Renewal                 = 0x00000004,
        PointsBundle            = 0x00000008,
        GamertagChange          = 0x00000010,
        GameDemo                = 0x00000020,
        GameTrailer             = 0x00000040,
        Theme                   = 0x00000080,
        Gameplay                = 0x00000100,
        FullGame                = 0x00000200,
        PromoPoints             = 0x00000400,
        Tile                    = 0x00000800,
        Trial                   = 0x00001000,
        Arcade                  = 0x00002000,
        Video                   = 0x00004000,
        MusicNetMTV             = 0x00008000, // MusicNet offers are not tracked by Xbox Live.  No offer should ever actually have this offer type.  It is used only for implementing the purchase and history flow for music.
        GameConsumable          = 0x00010000,
        SyncCastWMIS            = 0x00020000, // SyncCast/WMIS offers are not tracked by Xbox Live.  No offer should ever actually have this offer type.  It is used only for implementing the purchase and history flow for video.
        PcAccountCreation = 0x00040000,
        ArcadeTrial            = 0x00400000,  // for testing only
        Xbox1Game           = 0x00800000,  // for testing only
        XNACommunityGame = 0x00080000, // Special InGameContentEnumerate value for XNA Launcher to enum XNA Games
        AllContent              =
            Content | GameDemo | GameTrailer | Theme | FullGame | Tile | Arcade | Video | GameConsumable,
        All                     =
            Subscription | Content | Renewal | PointsBundle | GamertagChange | GameDemo | GameTrailer |
            Theme | Gameplay | FullGame | PromoPoints | Tile | Trial | Arcade | Video | GameConsumable,
    };

    public enum TaxTypeEnum : byte
    {
        NoTax = 0,
        Default = 1,
        GST = 2,
        VAT = 3,
        TaxNotApplicable = 4
    }

    public enum OfferingFrequencyEnum : byte
    {
        OneTimeCharge = 0,
        Monthly = 1,
        Quarterly = 2,
        BiAnnually = 3,
        Annually = 4
    }

    public enum OfferingRelationTypeEnum : byte
    {
        Invalid = 1,
        Base = 0,
        Renewal = 3,
        Trial = 4,
        Xbox1ToXenon = 5
    }

    public enum OfferingConvertMode : byte
    {
        Convert = 0,
        Renew = 1,
        Invalid = 2
    }

    [Flags]
    public enum OfferPolicies : uint
    {
        PerUserRights = 0x001,
        PerMachineRights = 0x002,
        Unrestricted = 0x004,
        OnlyPurchaseOnce = 0x100,
        RequiresVoucher = 0x200,
        DoNotEnumerate = 0x400,
        TrialOffer = 0x800,
        RequiresGeoFencing = 0x1000,
    }

    public enum OfferingSKUType : byte
    {
        RevenueSKU = 1,
        PromotionalSKU = 2
    }

    public enum DMPTransactionStatus : int
    {
        NoStatus = -1,        // no status id found
        Pending = 1,          // this state is used while making the call to SCS
        Success = 2,          // the API call succeeded
        Failed = 3,             // the API call failed
        Timeout = 4,          // the API call resulted in a timeout, so we don't know what happened in SCS
        Canceled = 5,        // the API call was cancelled successfully
        CancelFailed = 6,   // the API call succeeded and later a cancel attempt was made, but that failed
        RetryFailed = 7,     // a retry attempt was made, but it failed (eg SCS::PurchaseItem)
        MusicPurchasePending = 8,    // points have been deducted, now we are going to call MusicNet
        MusicPurchaseTimeout = 9,    // points have been deducted, but the MusicNet call timed out
        MusicPurchaseFailed = 10,    // points have been deducted, but the MusicNet call failed

        FailFast = 21, // for server testing only
        Stress = 22,  // for server testing only
        LongWaitTimeout = 23, // used by emulator to cause timeout by wait a long time
    }



    public enum QueueState :int
    {
        NoState = 3,
        SubscriptionBilling = 1,
        SubscriptionFulfillment = 2
    }

    [Flags]
    public enum QueryFlagsEnum : ushort
    {
        QueryForNew = 0x0001,
        QueryForRenewals = 0x0002,
        QueryForCurrent = 0x0004,
        QueryForExpired = 0x0008,
        QueryForSuspended = 0x0010,
    };

    // from Xbox1
    public enum RatingsEnum
    {
        ESRB_eCEarlyChildhood = (0 << 8) | 1,
        ESRB_EEveryone = (0 << 8) | 2,
        ESRB_E1010 = (0 << 8) | 3,
        ESRB_TTeen = (0 << 8) | 4,
        ESRB_MMature = (0 << 8) | 5,
        ESRB_AOAdultOriented = (0 << 8) | 6,
        ESRB_RPRatingPending = (0 << 8) | 7,
        PEGI_Ages3 = (1 << 8) | 11,
        PEGI_Ages7 = (1 << 8) | 12,
        PEGI_Ages12 = (1 << 8) | 13,
        PEGI_Ages16 = (1 << 8) | 14,
        PEGI_Ages18 = (1 << 8) | 15,
        PEGIFinland_Ages3 = (2 << 8) | 21,
        PEGIFinland_Ages7 = (2 << 8) | 22,
        PEGIFinland_Ages11 = (2 << 8) | 23,
        PEGIFinland_Ages15 = (2 << 8) | 24,
        PEGIFinland_Ages18 = (2 << 8) | 25,
        PEGIPortugal_Ages4 = (3 << 8) | 31,
        PEGIPortugal_Ages6 = (3 << 8) | 32,
        PEGIPortugal_Ages12 = (3 << 8) | 33,
        PEGIPortugal_Ages16 = (3 << 8) | 34,
        PEGIPortugal_Ages18 = (3 << 8) | 35,
        CERO_AllAges = (4 << 8) | 41,
        CERO_12 = (4 << 8) | 42,
        CERO_15 = (4 << 8) | 43,
        CERO_18 = (4 << 8) | 44,
        CERO_Standard = (4 << 8) | 45,
        USK_Releasedwithoutagerestriction = (5 << 8) | 51,
        USK_Releasedstartingfrom6years = (5 << 8) | 52,
        USK_Releasedstartingfrom12years = (5 << 8) | 53,
        USK_Releasedstartingfrom16years = (5 << 8) | 54,
        USK_Noyouthrelease = (5 << 8) | 55,
        KMRB_All = (6 << 8) | 61,
        KMRB_12year = (6 << 8) | 62,
        KMRB_15year = (6 << 8) | 63,
        KMRB_18year = (6 << 8) | 64,
        KMRB_Restricted = (6 << 8) | 65,
        OFLC_AU_G_General = (7 << 8) | 71,
        OFLC_AU_G8_Suitableforchildren8yearsandover = (7 << 8) | 72,
        OFLC_AU_M15_Recommendedformatureaudiences15yearsandover = (7 << 8) | 73,
        OFLC_AU_MA15_Recommendedformatureaudiences15yearsandoverwithlegalrestrictions = (7 << 8) | 74,
        OFLC_AU_RC_RefusedClassification = (7 << 8) | 75,
        OFLC_NZ_Unrestricted = (8 << 8) | 81,
        OFLC_NZ_R13 = (8 << 8) | 82,
        OFLC_NZ_R16 = (8 << 8) | 83,
        OFLC_NZ_R18 = (8 << 8) | 84,
        OFLC_NZ_R18Violence = (8 << 8) | 85,
        OFLC_NZ_RC_RefusedClassification = (8 << 8) | 86,
        All = (9 << 8) | 91,
        OlderThan12 = (9 << 8) | 92,
        OlderThan14 = (9 << 8) | 93,
        OlderThan16 = (9 << 8) | 94,
        OlderThan18 = (9 << 8) | 95,
    }

    /// <summary>
    /// Genre class to add some new genres to both Game and Media
    /// </summary>
    public class XbosGenre
    {
        public static int[] _genreIDs = { 186000000, 187000000, 187010000, 187010100, 187010200, 187010300, 187010400, 187020000, 187030000, 187040000, 187050000, 187060000,
            586000000, 587000000, 587010000, 587020000, 587030000, 587040000, 587050000, 587060000, 587070000, 587080000, 587030100, 587030200 };
        public static int[] _genreIDs1 = { 186000000, 187000000, 187010000, 187010100, 187010200, 187010300, 187010400, 187020000, 187030000, 187040000, 187050000, 187060000 };
        public static int[] _genreIDs5 = { 586000000, 587000000, 587010000, 587020000, 587030000, 587040000, 587050000, 587060000, 587070000, 587080000, 587030100, 587030200 };

        public static int[] _cultureIDs = { 1033, 2057, 3076 };
        public static string[] _cultureNames = { "Xbos Test US-EN ", "Xbos Test UK-EN ", "Xbos Test HK-CH\u00F3 " };

        public static string[] _sqlGenres = {
            "exec [dbo].[p_pcat_AddGenre] @genreId=186000000, @productTypeId=1, @parentGenreId=NULL, @genreName=N'XbosTest Root86', @resourceName=N'STRING_GENRE_86'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187000000, @productTypeId=1, @parentGenreId=NULL, @genreName=N'XbosTest Root87', @resourceName=N'STRING_GENRE_87'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187010000, @productTypeId=1, @parentGenreId=187000000, @genreName=N'XbosTest 87-01', @resourceName=N'STRING_GENRE_87-01'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187010100, @productTypeId=1, @parentGenreId=187010000, @genreName=N'XbosTest 87-01-01', @resourceName=N'STRING_GENRE_87-01-01'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187010200, @productTypeId=1, @parentGenreId=187010000, @genreName=N'XbosTest 87-01-02', @resourceName=N'STRING_GENRE_87-01-02'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187010300, @productTypeId=1, @parentGenreId=187010000, @genreName=N'XbosTest 87-01-03', @resourceName=N'STRING_GENRE_87-01-03'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187010400, @productTypeId=1, @parentGenreId=187010000, @genreName=N'XbosTest 87-01-04', @resourceName=N'STRING_GENRE_87-01-04'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187020000, @productTypeId=1, @parentGenreId=187000000, @genreName=N'XbosTest 87-02', @resourceName=N'STRING_GENRE_87-02'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187030000, @productTypeId=1, @parentGenreId=187000000, @genreName=N'XbosTest 87-03', @resourceName=N'STRING_GENRE_87-03'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187040000, @productTypeId=1, @parentGenreId=187000000, @genreName=N'XbosTest 87-04', @resourceName=N'STRING_GENRE_87-04'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187050000, @productTypeId=1, @parentGenreId=187000000, @genreName=N'XbosTest 87-05', @resourceName=N'STRING_GENRE_87-05'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=187060000, @productTypeId=1, @parentGenreId=187000000, @genreName=N'XbosTest 87-06', @resourceName=N'STRING_GENRE_87-06'",

            "exec [dbo].[p_pcat_AddGenre] @genreId=586000000, @productTypeId=5, @parentGenreId=NULL, @genreName=N'XbosTest Root86 5-Marketplace', @resourceName=N'STRING_GENRE_M5_86'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587000000, @productTypeId=5, @parentGenreId=NULL, @genreName=N'XbosTest Root87 5-Marketplace', @resourceName=N'STRING_GENRE_M5_87'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587010000, @productTypeId=5, @parentGenreId=587000000, @genreName=N'XbosTest M5-87-01', @resourceName=N'STRING_GENRE_M5_87-01'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587020000, @productTypeId=5, @parentGenreId=587000000, @genreName=N'XbosTest M5-87-02', @resourceName=N'STRING_GENRE_M5_87-02'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587030000, @productTypeId=5, @parentGenreId=587000000, @genreName=N'XbosTest M5-87-03', @resourceName=N'STRING_GENRE_M5_87-03'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587030100, @productTypeId=5, @parentGenreId=587030000, @genreName=N'XbosTest M5-87-03-01', @resourceName=N'STRING_GENRE_M5_87-03-01'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587030200, @productTypeId=5, @parentGenreId=587030000, @genreName=N'XbosTest M5-87-03-02', @resourceName=N'STRING_GENRE_M5_87-03-02'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587040000, @productTypeId=5, @parentGenreId=587000000, @genreName=N'XbosTest M5-87-04', @resourceName=N'STRING_GENRE_M5_87-04'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587050000, @productTypeId=5, @parentGenreId=587000000, @genreName=N'XbosTest M5-87-05', @resourceName=N'STRING_GENRE_M5_87-05'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587060000, @productTypeId=5, @parentGenreId=587000000, @genreName=N'XbosTest M5-87-06', @resourceName=N'STRING_GENRE_M5_87-06'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587070000, @productTypeId=5, @parentGenreId=587000000, @genreName=N'XbosTest M5-87-07', @resourceName=N'STRING_GENRE_M5_87-07'",
            "exec [dbo].[p_pcat_AddGenre] @genreId=587080000, @productTypeId=5, @parentGenreId=587000000, @genreName=N'XbosTest M5-87-08', @resourceName=N'STRING_GENRE_M5_87-08'",
        };

        // the two sp will take care of existing genres
        public static void InitGenres()
        {
            int iRet = 0;
            string sql = "";

            // main genres
            for (int i = 0; i < _sqlGenres.Length; i++)
            {
                iRet = UodbWS.ExecuteSQLNonQuery(_sqlGenres[i], null);  // all physical partitions
            }

            // localized genre names
            for (int iCul = 0; iCul < _cultureIDs.Length; iCul++)
            {
                for (int i = 0; i < _genreIDs.Length; i++)
                {
                    sql = "exec [dbo].[p_svc_insert_genre_localized_text] @genreId=" + _genreIDs[i].ToString() + ", @cultureId=" + _cultureIDs[iCul] + ", @genreName=N'" + _cultureNames[iCul] + _genreIDs[i].ToString() + "'";
                    UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions
                }
            }
        }

        public static void CreateTitleOffer(uint genreId, uint titleId, byte ratingId, int numOffers)
        {
            CreateTitleOffer(genreId, titleId, ratingId, numOffers, 2);
        }

        public static void CreateTitleOffer(uint genreId, uint titleId, byte ratingId, int numOffers, byte consoleTypeId)
        {
            XbosTitle title = new XbosTitle();
            title.GenreId = genreId;
            title.TitleId = titleId;
            title.RatingSystemId = 0; // US
            title.RatingId = ratingId;
            title.ConsoleTypeId = consoleTypeId;
            title.Create();
            title.AddOffer(numOffers);
        }

        public static void CreateTitleOffer(uint genreId, uint titleId, byte ratingId, int[] offerTypes, int[] numOffers)
        {
            XbosTitle title = new XbosTitle();
            title.GenreId = genreId;
            title.TitleId = titleId;
            title.RatingSystemId = 0;   // US
            title.RatingId = ratingId;
            title.Create();
            for (int i = 0; i < offerTypes.GetLength(0); i++)
            {
                title.AddOffer(numOffers[i], offerTypes[i]);
            }
        }
    }

    /// <summary>
    /// Title class for Uodb loading purpose
    /// </summary>
    public class XbosTitle
    {
        public bool CleanTitle = true;

        public ArrayList Offers;
        public ArrayList AssociatedOffers;
        private ulong _lastOfferId;

        private int cultureId;  // can be calculated from CountryId and LanguageId
        private byte ratingId;  // can be calculated from RatingSystemId and RatingRank

        public byte CountryId;      // optional
        public ushort LanguageId;   // optional
        public byte RatingSystemId; // optional, can get from CountryId
        public byte RatingRank;     // optional
        public uint TitleId;
        public byte ConsoleTypeId;
        public uint GenreId;
        public string Name = "";
        public string SellText = "";
        public string Publisher = "";
        public string Developer = "";
        public string GenreText = "";

        public byte[] CountryIds;   // for game rating
        public byte[] RatingSystemIds;
        public byte[] RatingRanks;

        public int[] CultureIds;
        public string[] Names;
        public string[] SellTexts;
        public string[] Publishers;
        public string[] Developers;
        public string[] GenreTexts;

        // for GetTitleDetails/EnumerateTitles
        public bool SubscriptionContent;
        public bool ThemeContent;
        public bool DemoContent;
        public bool TrailerContent;
        public bool Played;

        public bool NewContentExists;
        public uint PurchaseContentCount;
        public uint TotalContentCount;

        public int CultureId
        {
            get { return cultureId; }
            set { cultureId = value; }
        }

        public byte RatingId
        {
            get { return ratingId; }
            set { ratingId = value; }
        }

        public ulong NextOfferId()
        {
            return _lastOfferId + (ulong)XbosOffer.RandGen.Next(1, int.MaxValue);
        }

        // set all default values
        public XbosTitle()
        {
            SetDefaults();
        }

        public XbosTitle(uint titleId)
            : this(titleId, true)
        {
        }

        public XbosTitle(uint titleId, bool cleanTitle)
        {
            SetDefaults();
            TitleId = titleId;
            CleanTitle = cleanTitle;
        }

        public XbosTitle(uint titleId, uint genreId)
            : this(titleId, genreId, true)
        {
        }

        public XbosTitle(uint titleId, uint genreId, bool cleanTitle)
        {
            SetDefaults();
            TitleId = titleId;
            GenreId = genreId;
            CleanTitle = cleanTitle;
        }

        public void ClearFlags()
        {
            SubscriptionContent = false;
            ThemeContent = false;
            DemoContent = false;
            TrailerContent = false;
            Played = false;

            NewContentExists = false;
            PurchaseContentCount = 0;
            TotalContentCount = 0;
        }

        private void SetDefaults()
        {
            Offers = new ArrayList(4);          // init size is 4
            AssociatedOffers = new ArrayList(4);// init size is 4

            cultureId = 1033;   // en-US, can be calculated from CountryId and LanguageId
            ratingId = 2;       // ESRB - E (Everyone), can be calculated from RatingSystemId and RatingRank

            CountryId = 0;      // optional
            LanguageId = 0;     // optional
            RatingSystemId = 0; // can get from CountryId
            RatingRank = 2;         // optional
            TitleId = 0x60340000;   // Xbos test titles starting point
            ConsoleTypeId = 2;      // xenon, // 0 - xbox1, 1 - xbox.com, 2 - Xenon, 3 - marketplace only
            GenreId = 503000000;    // media - gaming community videos

            CountryIds = new byte[XbosWS.TotalLiveCountryCount];
            RatingSystemIds = new byte[XbosWS.TotalLiveCountryCount];
            RatingRanks = new byte[XbosWS.TotalLiveCountryCount];

            CultureIds = new int[XbosWS.TotalLiveCultureCount];
            Names = new string[XbosWS.TotalLiveCultureCount];
            SellTexts = new string[XbosWS.TotalLiveCultureCount];
            Publishers = new string[XbosWS.TotalLiveCultureCount];
            Developers = new string[XbosWS.TotalLiveCultureCount];
            GenreTexts = new string[XbosWS.TotalLiveCultureCount];

            ClearFlags();
        }

        private void InitStrings()
        {
            Name = (Name.Length != 0) ? Name : string.Format("Xbos Test Title 0x{0:X} ({1})", TitleId, cultureId);
            SellText = (SellText.Length != 0) ? SellText : string.Format("Xbos Test Sell Text 0x{0:X} ({1})", TitleId, cultureId);
            Publisher = (Publisher.Length != 0) ? Publisher : string.Format("Xbos Test Publisher 0x{0:X} ({1})", TitleId, cultureId);
            Developer = (Developer.Length != 0) ? Developer : string.Format("Xbos Test Developer 0x{0:X} ({1})", TitleId, cultureId);
            GenreText = (GenreText.Length != 0) ? GenreText : string.Format("Xbos Test Genre 0x{0:X} ({1})", TitleId, cultureId);
        }

        public bool Create()
        {
            int i;
            bool addTitle = true;

            // prepare for the offer id
            _lastOfferId = TitleId;
            _lastOfferId = _lastOfferId << 32;

            // fail if no valid culture found
            if (CountryId != 0 && LanguageId != 0)
            {
                if ((cultureId = CountryLanguage.GetCultureId(CountryId, LanguageId)) == -1)
                    return false;
            }

            // calculate ratingId
            if (ratingId == XbosWS.RATING_ID_NONE)
                ratingId = XbosWS.GetRatingId(RatingSystemId, RatingRank);

            InitStrings();
            if (CultureIds[0] == 0)
            {
                CultureIds[0] = cultureId;
            }

            // if title already exists, just skip and do nothing
            if (!CleanTitle)
            {
                if (XbosWS.DoesTitleExist(TitleId))
                    addTitle = false;
            }

            if (addTitle)
            {
                ContentOfferLoader.CleanTitle(TitleId);
            }
            // p_svc_insert_titles checks the existing title first
            ContentOfferLoader.InsertTitle(TitleId, ConsoleTypeId);
            // p_svc_insert_title_genre will always check if the genre/title pair already exists first
            ContentOfferLoader.AddTitleGenre(TitleId, GenreId);
            ContentOfferLoader.InsertTitleRating(TitleId, RatingSystemId, ratingId);

            // different countries have different game rating
            for (i = 0; i < CountryIds.GetLength(0) && CountryIds[i] != 0; i++)
            {
                RatingSystemIds[i] = XbosWS.GetRatingSystemIdFromCountry(CountryIds[i]);
                if (RatingSystemIds[i] != XbosWS.RATING_SYS_NONE)
                {
                    if (RatingRanks[i] == 0)
                    {
                        RatingRanks[i] = 4; // 4 is a valid rating in most rating system (except rating system 3 and 11)
                        // now Portugal and South Africa are live supported country. Some speical treatment
                        if (RatingSystemIds[i] == 3)    // Protugal
                            RatingRanks[i] = 3;
                        else if (RatingSystemIds[i] == 11)  // South Africa
                            RatingRanks[i] = 6;
                    }

                    byte tempRatingId = XbosWS.GetRatingId(RatingSystemIds[i], RatingRanks[i]);
                    // p_svc_insert_title_rating will always check if the rating already exists first
                    ContentOfferLoader.InsertTitleRating(TitleId, RatingSystemIds[i], tempRatingId);
                }
                else
                    RatingRanks[i] = XbosWS.RATING_ID_NONE;
            }

            // all live supported cultures
            for (i = 0; i < CultureIds.GetLength(0) && CultureIds[i] != 0; i++)
            {
                Names[i] = string.Format("Xbos Test Title 0x{0:X} ({1})", TitleId, CultureIds[i]);
                SellTexts[i] = string.Format("Xbos Test Sell Text 0x{0:X} ({1})", TitleId, CultureIds[i]);
                Publishers[i] = string.Format("Xbos Test Publisher 0x{0:X} ({1})", TitleId, CultureIds[i]);
                Developers[i] = string.Format("Xbos Test Developer 0x{0:X} ({1})", TitleId, CultureIds[i]);
                GenreTexts[i] = string.Format("Xbos Test Genre 0x{0:X} ({1})", TitleId, CultureIds[i]);

                // p_svc_insert_title_culture_details will always check if the culture already exists first
                ContentOfferLoader.InsertTitleCultureDetails(TitleId, CultureIds[i], Names[i], SellTexts[i], Publishers[i], Developers[i], GenreTexts[i]);
            }

            return true;
        }

        public bool CreateWithOneOffer()
        {
            bool ret = Create();
            if (ret)
                ret = AddOffer();
            return ret;
        }

        // use this method only when you need to add more offers to the same content
        // in other words, don't use this method to add the first offer to this content
        public bool AddOffer(XbosContent content)
        {
            // add content and offer
            ulong offerId1;
            offerId1 = NextOfferId();
            if (CleanTitle)
            {
                // clean content too if no offer refers to this content
                ContentOfferLoader.CleanOffers(offerId1);
            }
            XbosOffer offer1 = new XbosOffer(this, offerId1);
            offer1.CleanOffer = CleanTitle;
            offer1.Create(content);

            return true;
        }

        public bool AddOffer()
        {
            return AddOffer(1);
        }

        public bool AddOffer(int numOffers)
        {
            return AddOffer(numOffers, (int)OfferingTypeEnum.Content);
        }

        public bool AddOffer(int numOffers, int offerType)
        {
            return AddOffer(numOffers, offerType, DateTime.UtcNow.AddYears(-2), DateTime.UtcNow.AddYears(2));
        }

        public bool AddOffer(int numOffers, int offerType, DateTime startDate, DateTime endDate)
        {
            // add content and offer
            ulong offerId1;
            for (int i = 0; i < numOffers; i++)
            {
                offerId1 = NextOfferId();
                XbosOffer offer1 = new XbosOffer(this, offerId1);
                offer1.CleanOffer = CleanTitle;
                offer1.RegionStartDate = startDate;
                offer1.RegionEndDate = endDate;
                offer1.OfferType = offerType;
                offer1.CreateWithContent();
            }

            return true;
        }

        public bool AddAssociatedOffer(XbosOffer offer)
        {
            ContentOfferLoader.InsertAssociatedOffer(TitleId, offer.OfferId);
            AssociatedOffers.Add(offer);
            return true;
        }

        public void TitleHasPlayed(ulong userPuid)
        {
            ContentOfferLoader.AddUserPlayedTitle(userPuid, TitleId, DateTime.UtcNow.AddMonths(-2));
            this.Played = true;
        }
    }

    /// <summary>
    /// Offer class for Uodb loading purpose
    /// Cannot guarantee that the offer id is unique in the title
    /// </summary>
    public class XbosOffer
    {
        public static ServerTestFramework.Utilities.RandomEx RandGen = new ServerTestFramework.Utilities.RandomEx();

        public class OfferRegion
        {
            public int PaymentType = (int)PaymentTypeEnum.Points;
            public int PriceWhole = RandGen.Next(1, 300);     // for free offer, have to be set explicitly
            public int PriceFractional = 0;
            public ushort OfferDetails = 0;

            public OfferRegion()
            {
            }

            public OfferRegion(int paymentType, int wholePrice)
            {
                PaymentType = paymentType;
                PriceWhole = wholePrice;
            }

            public void Clone(OfferRegion other)
            {
                this.PaymentType = other.PaymentType;
                this.PriceWhole = other.PriceWhole;
                this.PriceFractional = other.PriceFractional;
                this.OfferDetails = other.OfferDetails;
            }
        }

        public static string OFFER_VOUCHER_CODE = "T0000-00000-00000-00000-00000";
        public static string OFFER_VOUCHER_HASH = "31FAE513EF0964A1BE6A4CF10FFE929C29730921";

        public static string OFFER_VOUCHER_CODE2 = "T0000-00000-00000-00000-00001";
        public static string OFFER_VOUCHER_HASH2 = "A7029A3A657D845A8EDAE1A9949A25DF56800451";

        public XbosContent OfferContent;    // note: the same content can be shared by multiple offers
        public XbosTitle offerTitle = null;

        public bool CleanOffer = true;

        // from title
        public uint TitleId;
        public int CultureId;
        public byte CountryId;

        public int[] CultureIds;
        public string[] Names;
        public string[] SellTexts;
        public byte[] CountryIds;

        public ulong OfferId;
        public int PackageSize;
        public int InstallSize;
        public int BitFilter;
        public int OfferType;
        public string FriendlyName = "";
        public byte ConsoleTypeId;  // now, the offer level console type is not used. It is only at title level
        public int PolicyFlags;
        public int LicenseBits;
        public int ESRBId;
        public byte Cancelable;
        public string BillingSvcComp;
        public int OfferFrequecyId;
        public DateTime OfferStartDate;
        public DateTime OfferEndDate;
        public string Name = "";
        public string SellText = "";

        public int TierRequired;
        public DateTime RegionStartDate;
        public DateTime RegionEndDate;
        public string Boid;
        public int VoucherUseCount;
        public ArrayList OfferRegions = new ArrayList(1);

        // for ContenteDetails and ContentEnumerate
        public bool HasPurchased;
        public bool UserHasViewed;
        public byte TierReturned;
        public bool IsRecentContent;

        // in-game and consumable
        public ulong PreviewOfferId;
        public Asset OfferAsset;

        public XbosOffer(XbosTitle title)
        {
            SetDefaults();
            offerTitle = title;
            TitleId = title.TitleId;
            CultureId = title.CultureId;
            OfferId = title.NextOfferId();
        }

        public XbosOffer(XbosTitle title, ulong offerId)
        {
            SetDefaults();
            offerTitle = title;
            TitleId = title.TitleId;
            CultureId = title.CultureId;
            OfferId = offerId;
        }

        public XbosOffer(uint titleId, ulong offerId)
        {
            SetDefaults();
            TitleId = titleId;
            OfferId = offerId;
        }

        public XbosOffer(uint titleId, int cultureId, ulong offerId)
        {
            SetDefaults();
            TitleId = titleId;
            CultureId = cultureId;
            OfferId = offerId;
        }

        public void ClearFlags()
        {
            HasPurchased = false;
            UserHasViewed = false;
            TierReturned = 3;
            IsRecentContent = false;
        }

        public void SetDefaults()
        {
            OfferId = TitleId;
            OfferId = (OfferId << 32) + (ulong)RandGen.Next(1, int.MaxValue);
            CultureId = 1033;
            CountryId = 103;

            CultureIds = new int[XbosWS.TotalLiveCultureCount];
            Names = new string[XbosWS.TotalLiveCultureCount];
            SellTexts = new string[XbosWS.TotalLiveCultureCount];
            CountryIds = new byte[XbosWS.TotalLiveCountryCount];

            OfferContent = new XbosContent();
            PackageSize = OfferContent.PackageSize;
            InstallSize = OfferContent.InstallSize;

            BitFilter = 1;
            OfferType = (int)OfferingTypeEnum.Content;
            ConsoleTypeId = 2; // 0 - xbox1, 1 - xbox.com, 2 - Xenon, 3 - marketplace only
            PolicyFlags = (int)OfferPolicies.PerMachineRights | (int)OfferPolicies.PerUserRights;
            LicenseBits = 0;
            ESRBId = 0;
            Cancelable = 0;
            BillingSvcComp = "00000000-0000-0000-0000-000000000000";
            OfferFrequecyId = 0;
            OfferStartDate = DateTime.UtcNow.AddYears(-2);
            OfferEndDate = DateTime.UtcNow.AddYears(2);

            TierRequired = 9;   // default will be both tier 3 and 6
            RegionStartDate = DateTime.UtcNow.AddYears(-2);
            RegionEndDate = DateTime.UtcNow.AddYears(2);
            Boid = "";
            VoucherUseCount = -1;   // unlimited use

            ClearFlags();

            // in-game and consumable
            PreviewOfferId = 0;
            // Asset constructor default values are uint.MaxValue and int.MinValue. But for an offer is not consumable,
            // the default values are zeros. So later the default values will be set to zeros for non-consumable offers.
            OfferAsset = new Asset();

            // by default, only the first OfferRegion is used.
            OfferRegion region = new OfferRegion();
            OfferRegions.Add(region);
        }

        // one offer, one content. The content will be creatd for you.
        public bool CreateWithContent()
        {
            return CreateWithContent(null, null);
        }

        public bool CreateWithContent(byte[] contentId, string contentXrl)
        {
            if (CleanOffer)
            {
                // clean content too if no offer refers to this content
                ContentOfferLoader.CleanOffers(OfferId);
            }

            // create the content for this offer
            if (contentId != null)
                OfferContent.Create(contentId, contentXrl);
            else
                OfferContent.Create();

            return Create();
        }

        // need a content already created
        // don't do CleanOffers here because it may delete the content
        public bool Create(XbosContent content)
        {
            OfferContent = content;
            PackageSize = content.PackageSize;
            InstallSize = content.InstallSize;
            return Create();
        }

        private bool Create()
        {
            // get the countryId from cultureId if CountryId is default value and CultureId is not default value
            if (CountryId == 103 && CultureId != 1033)
                CountryId = XbosWS.GetLiveCountryIdFromCulture(CultureId);

            FriendlyName = (FriendlyName.Length != 0) ? FriendlyName : string.Format("Xbos Test Offer 0x{0:X}", OfferId);
            Name = (Name.Length != 0) ? Name : string.Format("Xbos Testoffer 0x{0:X} ({1})", OfferId, CultureId);
            SellText = (SellText.Length != 0) ? SellText : string.Format("Xbos Testoffer SellText 0x{0:X} ({1})", OfferId, CultureId);

            // prepare some returned values
            if (this.TierRequired == (int)TierEnum.Gold)
                this.TierReturned = (byte)this.TierRequired;

            // add asset to this offer, need to generate the assetId somehow
            // and change OfferType to consumables. AssetID = uint.MaxValue means not an asset
            // also allow quantity is 0 or some negative numbers ??
            if (OfferAsset.AssetID == uint.MaxValue && OfferAsset.Quantity > int.MinValue)
            {
                if (this.offerTitle != null)
                    OfferAsset.AssetID = (uint)(this.offerTitle.Offers.Count + 1);
                else
                    OfferAsset.AssetID = (uint)(OfferId & 0xFFFFFFFF);
            }
            if (OfferAsset.AssetID < uint.MaxValue && OfferAsset.Quantity > int.MinValue)
            {
                OfferType = (int)OfferingTypeEnum.GameConsumable;
            }

            // for testing purpose, don't change the policy flag to unrestricted
            /*
            // for free offers, the policyflag should be unrestricted excepte for Ipod download (free, per machine)
            bool free = true;
            foreach (OfferRegion region in OfferRegions)
            {
                if (region.PriceWhole != 0 || region.PriceFractional != 0)
                {
                    free = false;
                    break;
                }
            }
            // don't make it Unrestricted if it is PerMachine license (for IPod download)
            if (this.PolicyFlags != (int)OfferPolicies.PerMachineRights && free)
                this.PolicyFlags = (int)OfferPolicies.Unrestricted;
            */

            ContentOfferLoader.AddOffer(TitleId, OfferId, PackageSize, InstallSize, BitFilter, OfferType, FriendlyName, ConsoleTypeId,
                OfferContent.ContentId, PolicyFlags, LicenseBits, ESRBId, Cancelable, BillingSvcComp, OfferFrequecyId, OfferStartDate, OfferEndDate);

            // different cultures for this offer
            if (CultureIds[0] == 0)
            {
                CultureIds[0] = CultureId;
            }
            for (int j = 0; j < CultureIds.GetLength(0) && CultureIds[j] != 0; j++)
            {
                Names[j] = string.Format("Xbos Testoffer 0x{0:X} ({1})", OfferId, CultureIds[j]);
                SellTexts[j] = string.Format("Xbos Testoffer SellText 0x{0:X} ({1})", OfferId, CultureIds[j]);
                ContentOfferLoader.AddOfferCultureDetails(OfferId, CultureIds[j], Names[j], SellTexts[j]);
            }

            // different countried(regions) for this offer
            if (CountryIds[0] == 0)
            {
                CountryIds[0] = CountryId;
            }
            if (TierRequired == (int)TierEnum.Silver || TierRequired == (int)TierEnum.Gold)
            {
                AddOfferRegion(TierRequired, RegionStartDate);
            }
            else if (TierRequired == (int)TierEnum.All) // all defined tiers (Silver, Gold, FamilyGold)
            {
                AddOfferRegion(3, RegionStartDate);
                AddOfferRegion(6, RegionStartDate);
                AddOfferRegion(9, RegionStartDate);
            }

            int CONTENT_REVENUE_SKU_ID = 5001; // using test SKU
            int OFFER_CAMPAIGN = 55; // using test Campaign
            // add Sku Id and Campaign if not existing
            ContentOfferLoader.AddOfferSku((int)CONTENT_REVENUE_SKU_ID, OfferingSKUType.RevenueSKU, "XBX-00005", "Test SKU");
            ContentOfferLoader.AddOfferCampaign((int)OFFER_CAMPAIGN, "Test campaign");
            ContentOfferLoader.AddDmpOfferDetails(OfferId, CONTENT_REVENUE_SKU_ID, 2, OFFER_CAMPAIGN);

            // add a voucher code when any payment type is token
            foreach (OfferRegion region in OfferRegions)
            {
                if ((region.PaymentType & (int)PaymentTypeEnum.Token) != 0)
                {
                    // remove existing one first, use count -1 means unlimited
                    TokendbWS.AddVoucherForOffer(OFFER_VOUCHER_HASH, OfferId, VoucherUseCount, 0, 2);
                    break;
                }
            }

            // add preview offer
            if (PreviewOfferId > 0)
                ContentOfferLoader.AddPreviewOffer(OfferId, PreviewOfferId);

            // add asset to this offer
            if (OfferAsset.AssetID < uint.MaxValue && OfferAsset.Quantity > int.MinValue)
            {
                ContentOfferLoader.InsertOfferAsset(this.OfferId, this.TitleId, this.OfferAsset);
            }
            else
            {
                // have to make them to zeros because XeContentDetails and XeContentEnumerate are expecting that
                OfferAsset.AssetID = 0;
                OfferAsset.Quantity = 0;
            }

            // finally add this offer to Title Offers array
            if (this.offerTitle != null)
                this.offerTitle.Offers.Add(this);

            Global.RO.Info("##### Offer 0x" + OfferId.ToString("X") + " created ####");
            return true;
        }

        public void AddOfferRegion(int tierRequired, DateTime regionStartDate)
        {
            for (int i = 0; i < OfferRegions.Count && OfferRegions[i] != null; i++)
            {
                for (int j = 0; j < CountryIds.GetLength(0) && CountryIds[j] != 0; j++)
                {
                    ContentOfferLoader.AddOfferRegion(OfferId, CountryIds[j], tierRequired, ((OfferRegion)OfferRegions[i]).PaymentType, regionStartDate, RegionEndDate,
                        Boid, ((OfferRegion)OfferRegions[i]).PriceWhole, ((OfferRegion)OfferRegions[i]).PriceFractional, ((OfferRegion)OfferRegions[i]).OfferDetails);
                }
            }
        }

        public void UserHasPurchased(ulong userPuid, ulong machinePuid)
        {
            ContentOfferLoader.GrantContentLicense(userPuid, machinePuid, this.OfferId);
            this.HasPurchased = true;
        }

        /////////////////////////////////////////////////////////////////////////
        // some static functions

        public static void PurchaseAsset(ulong userPuid, ulong offerId)
        {
            ContentOfferLoader.GrantContentLicense(userPuid, XbosUser.DefaultMachinePuid, offerId);
        }

        public static void ConsumeAsset(ulong userPuid, ulong machinePuid, uint titleId, Asset[] assets)
        {
            XRLXeAssetConsume request = new XRLXeAssetConsume();
            request.UserPuid = userPuid;
            request.MachinePuid = machinePuid;
            request.TitleId = titleId;
            request.Assets = assets;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XRLXeAssetConsume failed: " + request.GetDumpString());
        }

        public static Asset[] EnumerateAsset(ulong userPuid, ulong machinePuid, uint titleId)
        {
            XRLXeAssetEnumerate request = new XRLXeAssetEnumerate();
            XRLXeAssetEnumerateResponse response = new XRLXeAssetEnumerateResponse();
            request.UserPuid = userPuid;
            request.MachinePuid = machinePuid;
            request.TitleId = titleId;

            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLXeAssetEnumerate failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeAssetEnumerate returned XErr=0x{0:x}", request.XErr));

            return response.Package.Assets;
        }

        public static XRLXeContentEnumerateResponse2 EnumerateContent(ulong userPuid, uint titleId)
        {
            XRLXeContentEnumerate2 request = new XRLXeContentEnumerate2();
            XRLXeContentEnumerateResponse2 response = new XRLXeContentEnumerateResponse2();

            request.UserPuid = userPuid;
            request.TierRequired = UodbWS.GetUserTier(userPuid);
            request.TitleID = titleId;
            request.SchemaVersion = WireData.MakeSchemaVersion(2, 0);

            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLXeContentEnumerate2 failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeContentEnumerate2 returned XErr=0x{0:x}", request.XErr));

            return response;
        }

        public static XRLInGameContentEnumerateResponse InGameEnumerateContent(ulong userPuid, uint titleId)
        {
            XRLInGameContentEnumerate request = new XRLInGameContentEnumerate();
            XRLInGameContentEnumerateResponse response = new XRLInGameContentEnumerateResponse();

            request.UserPuid = userPuid;
            request.TierRequired = UodbWS.GetUserTier(userPuid);
            request.TitleID = titleId;
            request.SchemaVersion = WireData.MakeSchemaVersion(2, 0);

            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLInGameContentEnumerate failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLInGameContentEnumerate returned XErr=0x{0:x}", request.XErr));

            return response;
        }

        public static XRLXeContentHistoryEnumerateResponse EnumerateContentHistory(ulong userPuid, ulong machinePuid)
        {
            XRLXeContentHistoryEnumerate request = new XRLXeContentHistoryEnumerate();
            XRLXeContentHistoryEnumerateResponse response = new XRLXeContentHistoryEnumerateResponse();

            request.UserPuid = userPuid;
            request.MachinePuid = machinePuid;
            request.SchemaVersion = WireData.MakeSchemaVersion(3, 0);

            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLXeContentHistoryEnumerate failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeContentHistoryEnumerate returned XErr=0x{0:x}", request.XErr));

            return response;
        }

        public static XRLXeOfferingVerifyTokenResponse OfferingVerifyToken(byte country, string token)
        {
            XRLXeOfferingVerifyToken request = new XRLXeOfferingVerifyToken();
            XRLXeOfferingVerifyTokenResponse response = new XRLXeOfferingVerifyTokenResponse();
            request.CountryId = country;
            request.Voucher = token;

            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLXeOfferingVerifyToken failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeOfferingVerifyToken returned XErr=0x{0:x}", request.XErr));

            return response;
        }

        public static XRLXeVerifyTokenResponse VerifyToken(ulong userPuid, ulong machinePuid, string token, uint storeId)
        {
            XRLXeVerifyToken request = new XRLXeVerifyToken();
            XRLXeVerifyTokenResponse response = new XRLXeVerifyTokenResponse();
            request.UserPuid = userPuid;
            request.MachinePuid = machinePuid;
            request.BillingToken = token;
            request.StoreId = storeId;

            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLXeVerifyToken failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeVerifyToken returned XErr=0x{0:x}", request.XErr));

            return response;
        }

        // The console id is stored in the database using the following
        // format: XE.DDDDDDDDDDDC where Ds are decimal digits and C
        // is the checksum of the decimal digits. The binary version
        // of the console id, which is what we're interested in, uses 5
        // bytes: 4 bytes and one nible for the decimal digits and the
        // remainining nibble for the checksum.
        public static UInt64 ConvertConsoleIdFromDecimalStringToUInt64(string str)
        {
            byte digit;
            char c;

            // Remove prefix and trailing spaces
            str = str.Trim().ToUpper();

            if (str.Length != 15 ||
              !str.StartsWith("XE."))
            {
                throw new Exception("Invalid console-id: " + str);
            }

            str = str.Remove(0, 3);

            // Convert significant digits
            UInt64 consoleId = 0;
            UInt32 checksum = 0;

            for (int i = 0; i < str.Length - 1; i++)
            {
                c = str[i];

                if (c < '0' || c > '9')
                    throw new Exception("Invalid console-id: " + str);

                digit = (byte)(c - '0');
                consoleId = (consoleId * 10) + digit;
                checksum += digit;
            }

            // Verify id range
            if (consoleId == 0 || consoleId > 0x0FFFFFFFFF)
                throw new Exception("Invalid console-id: " + str);

            // Verify checksum
            checksum %= 10;
            digit = (byte)(str[str.Length - 1] - '0');
            if ((byte)checksum != digit)
                throw new Exception("Invalid console-id: " + str);

            // Build console id by incorporating the checksum nibble and
            // applying the console-id mask

            consoleId = ((consoleId << 4) | checksum) | XOn.XboxId.XenonConsoleBase;

            return consoleId;
        }

        public static byte GetConsoleIdLastDigit(string str)
        {
            byte digit;
            char c;

            // Remove prefix and trailing spaces
            str = str.Trim().ToUpper();

            if (str.Length != 14 ||
              !str.StartsWith("XE."))
            {
                throw new Exception("Invalid console-id: " + str);
            }

            str = str.Remove(0, 3);

            // Convert significant digits
            UInt64 consoleId = 0;
            UInt32 checksum = 0;

            for (int i = 0; i < str.Length; i++)
            {
                c = str[i];

                if (c < '0' || c > '9')
                    throw new Exception("Invalid console-id: " + str);

                digit = (byte)(c - '0');
                consoleId = (consoleId * 10) + digit;
                checksum += digit;
            }

            // Verify id range
            if (consoleId == 0 || consoleId > 0x0FFFFFFFFF)
                throw new Exception("Invalid console-id: " + str);

            // Verify checksum
            checksum %= 10;
            digit = (byte)checksum;

            return digit;
        }

        public static XRLXeContentRefreshLicenseResponse ContentRefreshLicense(ulong userPuid, ulong machinePuid, ContentLicense license)
        {
            XRLXeContentRefreshLicense request = new XRLXeContentRefreshLicense();
            XRLXeContentRefreshLicenseResponse response = new XRLXeContentRefreshLicenseResponse();

            request.UserId = userPuid;
            request.MachineId = machinePuid;
            request.License = license.ToArray();

            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLXeContentRefreshLicense execute failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeContentRefreshLicense returned XErr=0x{0:x}", request.XErr));

            return response;
        }

        public static bool FindMatchMachineLicense(ulong userPuid, ulong machinePuid, string consoleId, byte[] contentId)
        {
            ulong licenseeId = ContentLicense.RevertByteOrder(ConvertConsoleIdFromDecimalStringToUInt64(consoleId));

            ContentLicense license = new ContentLicense();
            license.body.ContentId = contentId;
            XRLXeContentRefreshLicenseResponse response = ContentRefreshLicense(userPuid, machinePuid, license);

            license.ReadBytes(response.License);
            int count = license.body.GetUsedLicenseeCount();
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (licenseeId == license.body.licensees[i].licenseeId)
                {
                    found = true;
                    break;
                }
            }

            return found;
        }

        public static void ContentUpdateAccessTimes(ulong userPuid, uint titleId, uint titleCategories)
        {
            XRLXeContentUpdateAccessTimes updateAccess = new XRLXeContentUpdateAccessTimes();
            updateAccess.UserPuid = userPuid;
            updateAccess.TitleCategories = titleCategories;
            updateAccess.TitleID = titleId;
            if (!updateAccess.Execute())
                throw new UnexpectedTestResultException("XRLXeContentUpdateAccessTimes failed: " + updateAccess.GetDumpString());
            if (updateAccess.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeContentUpdateAccessTimes returned XErr=0x{0:x}", updateAccess.XErr));
        }

        public static void OfferPurchase(ulong offerid, XeUser user)
        {
            OfferPurchase(offerid, user, (uint)PaymentTypeEnum.Points);
        }

        public static void OfferPurchase(ulong[] offerIds, XeUser user)
        {
            OfferPurchase(offerIds, user, (uint)PaymentTypeEnum.Points, "", "");
        }

        public static void OfferPurchase(ulong offerid, XeUser user, uint paymentType)
        {
            OfferPurchase(offerid, user, paymentType, "", "");
        }

        public static void OfferPurchase(ulong offerid, XeUser user, uint paymentType, string token, string paymentIntrumentId)
        {
            OfferPurchase(new ulong[] { offerid }, user, paymentType, token, paymentIntrumentId);
        }

        public static void OfferPurchase(ulong[] offerIds, XeUser user, uint paymentType, string token, string paymentIntrumentId)
        {
            OfferPurchase(offerIds, user, paymentType, token, paymentIntrumentId, HResult.S_OK, null);
        }

        public static void OfferPurchase(ulong[] offerIds, XeUser user, uint paymentType, string token, string paymentIntrumentId, uint expectedHR, string customeHeader)
        {
            XRLXeOfferPurchase purchaseRequest = new XRLXeOfferPurchase();
            purchaseRequest.UserPuid = user.UserPuid;
            purchaseRequest.CountryID = user.CountryId;
            purchaseRequest.LanguageID = user.LanguageId;
            purchaseRequest.Tier = (byte)UodbWS.GetUserTier(user.UserPuid);
            purchaseRequest.MachinePuid = user.MachinePuid;
            purchaseRequest.OfferID = 0;
            purchaseRequest.OfferIDs = offerIds;
            purchaseRequest.PaymentType = paymentType;
            purchaseRequest.BillingToken = token;
            purchaseRequest.PaymentInstrumentID = paymentIntrumentId;

            OfferPurchase(purchaseRequest, expectedHR, customeHeader);
        }
        
        public static void OfferPurchase(ulong offerid, XblUser user)
        {
            OfferPurchase(offerid, user, (uint)PaymentTypeEnum.Points);
        }

        public static void OfferPurchase(ulong offerid, XblUser user, uint paymentType)
        {
            OfferPurchase(offerid, user, paymentType, "", "");
        }

        public static void OfferPurchase(ulong offerid, XblUser user, uint paymentType, string token, string paymentIntrumentId)
        {
            OfferPurchase(offerid, user, paymentType, token, paymentIntrumentId, 1);
        }

        public static void OfferPurchase(ulong offerid, XblUser user, uint paymentType, string token, string paymentIntrumentId, ushort languageId)
        {
            OfferPurchase(new ulong[] { offerid }, user, paymentType, token, paymentIntrumentId, languageId);
        }

        public static void OfferPurchase(ulong[] offerIDs, XblUser user)
        {
            OfferPurchase(offerIDs, user, (uint)PaymentTypeEnum.Points, "", "", 1);
        }

        public static void OfferPurchase(ulong[] offerIDs, XblUser user, uint paymentType, string token, string paymentIntrumentId, ushort languageId)
        {
            OfferPurchase(offerIDs, user, paymentType, token, paymentIntrumentId, languageId, HResult.S_OK, null);
        }

        public static void OfferPurchase(ulong[] offerIDs, XblUser user, uint paymentType, string token, string paymentIntrumentId, ushort languageId, uint expectedHR, string customHeader)
        {
            UacsCommon2 uacs = new UacsCommon2();
            XRLXeOfferPurchase purchaseRequest = new XRLXeOfferPurchase();
            purchaseRequest.UserPuid = user.Puid;
            purchaseRequest.CountryID = (byte)uacs.GetBillingInfo(user).CountryId;
            purchaseRequest.LanguageID = languageId;
            purchaseRequest.Tier = (byte)UodbWS.GetUserTier(user.Puid);
            purchaseRequest.MachinePuid = XbosUser.DefaultMachinePuid;
            purchaseRequest.OfferID = 0;
            purchaseRequest.OfferIDs = offerIDs;
            purchaseRequest.PaymentType = paymentType;
            purchaseRequest.BillingToken = token;
            purchaseRequest.PaymentInstrumentID = paymentIntrumentId;

            OfferPurchase(purchaseRequest, expectedHR, customHeader);
        }
        
        public static void OfferPurchase(XRLXeOfferPurchase purchaseRequest, uint expectedHR, string customHeader)
        {
            // set custom header for BIF
            if (!string.IsNullOrEmpty(customHeader))
                purchaseRequest.CustomHeader += customHeader;

            if (expectedHR == HResult.S_OK)
            {
                if (!purchaseRequest.Execute())
                    throw new UnexpectedTestResultException("XRLXeOfferPurchase failed: " + purchaseRequest.GetDumpString());
                if (purchaseRequest.XErr != HResult.S_OK)
                    throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchase returned XErr=0x{0:x}", purchaseRequest.XErr));
            }
            else
            {
                if (purchaseRequest.Execute())
                    throw new UnexpectedTestResultException("Expect XRLXeOfferPurchase to fail: " + purchaseRequest.GetDumpString());
                if (purchaseRequest.XErr != expectedHR)
                    throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchase returned XErr=0x{0:x} but was expecting 0x{1:x}", purchaseRequest.XErr, expectedHR));
            }
        }
        
        public static void XePurchaseMediaOffer(ulong userPuid, uint storeId, OfferMediaTypeExpectedPrice[] offers,
            uint paymentType, string piId, string billingToken)
        {
            XePurchaseMediaOffer(userPuid, storeId, offers, paymentType, piId, billingToken, null, HResult.S_OK, null);
        }

        public static void XePurchaseMediaOffer(ulong userPuid, uint storeId, OfferMediaTypeExpectedPrice[] offers, 
            uint paymentType, string piId, string billingToken, SubscriptionPurchaseInfo subInfo, uint errorCode, string customHeader)
        {
            XRLPurchaseMediaOffers request = new XRLPurchaseMediaOffers();

            request.UserPuid = userPuid;
            request.Offers = offers;
            request.PaymentType = paymentType;
            request.PaymentInstrumentID = piId;
            request.BillingToken = billingToken;
            request.StoreId = storeId;
            if (subInfo != null)
                request.SubscriptionPurchaseInfo = subInfo;

            // set custom header for BIF
            if (!string.IsNullOrEmpty(customHeader))
                request.CustomHeader += customHeader;

            Global.RO.Info("");
            Global.RO.Info("XePurchaseMediaOffer: userPuid = 0x" + userPuid.ToString("x"));
            bool result = request.Execute();

            if (errorCode > HResult.S_OK)
            {
                Global.RO.Info("Expecting error = 0x" + errorCode.ToString("X") + ", error returned = 0x" + request.XErr.ToString("X"));
                ValueCheck.IsFalse(result, "Request should fail, HResult = 0x" + errorCode.ToString("x"));
                ValueCheck.TestHR("request.XErr", errorCode, request.XErr);
            }
            else
            {
                Global.RO.Info("Request XErr code returned = 0x" + request.XErr.ToString("X"));
                ValueCheck.IsTrue(result, "Request should succeed");
                ValueCheck.TestHR("request.XErr", HResult.S_OK, request.XErr);
            }
        }

        public static void PurchaseCCSubscription(XeUser user, string paymentInstrument, Guid offerId, uint priceWhole, uint priceFractional, int mediaTypeId, uint timeExtendedInMonths)
        {
            Global.RO.Info("user 0x{0:X} purchase offer {1}", user.UserPuid, offerId);

            //OfferMediaExpected Price
            OfferMediaTypeExpectedPrice[] Offers = new OfferMediaTypeExpectedPrice[1];
            Offers[0] = new OfferMediaTypeExpectedPrice();
            Offers[0].ExpectedPriceFractional = priceFractional;
            Offers[0].ExpectedPriceWhole = priceWhole;
            Offers[0].OfferId = offerId;
            Offers[0].MediaTypeId = mediaTypeId;

            SubscriptionPurchaseInfo subInfo = new SubscriptionPurchaseInfo();
            subInfo.subscriptionTimeExtendedInMonths = timeExtendedInMonths;

            XbosOffer.XePurchaseMediaOffer(user.UserPuid, (uint)StoreEnum.Xbox, Offers, (uint)PaymentTypeEnum.CreditCard, paymentInstrument, null, subInfo, HResult.S_OK, null);
        }

        public static void OfferingCancel(ulong userPuid, ulong offerId)
        {
            XRLOfferingCancel cancel = new XRLOfferingCancel();
            cancel.userPuid = userPuid;
            cancel.offeringId = offerId;
            if (!cancel.Execute())
            {
                throw new UnexpectedTestResultException("Failed to cancel: " + cancel.GetDumpString());
            }
            ValueCheck.TestHR("Offering Cancel request.XErr", HResult.S_OK, cancel.XErr);
        }

        public static void PurchaseFreeGamerTagGeneral(ulong xuid)
        {
            ServerTestFramework.LiveService.Billing.WebService2.SvcProviderWrapper Provider= new ServerTestFramework.LiveService.Billing.WebService2.SvcProviderWrapper();

            Guid  offerId = XbosWS.EMSOfferInfo.OfferIdToOfferingGuid(Offers.GetBaseOfferId(Offers.BaseOffers.FreeGamertagChange));
            //ulong offerId = Offers.GetBaseOfferId(Offers.BaseOffers.FreeGamertagChange);
            ulong machinePuid = UacsCommon.CreateWM7MachineUid();

            RandomEx rnd = new RandomEx();
            string gamertag = rnd.GenerateRandomString("XEN", 15);
            string token = "";
            
            uint  hr  = Provider.PurchaseGamertag(xuid, machinePuid, offerId, ServerTestFramework.LiveService.Billing.WebService2.PaymentTypeEnum.Points, gamertag, token);

            if (hr != HResult.S_OK) 
                throw new UnexpectedTestResultException(String.Format("PurchaseGamertag returned {0}", hr) );

            Global.RO.Info("Purchased Free Gamertag.");
        }

        public static uint GetPointsBalance(ulong userPuid)
        {
            XRLXeGetPointsBalance request = new XRLXeGetPointsBalance();
            XRLXeGetPointsBalanceResponse response = new XRLXeGetPointsBalanceResponse();
            request.userPuid = userPuid;

            if (!request.Execute(out response))
                throw new Exception("XRLXeGetPointsBalance failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new Exception(String.Format("XRLXeGetPointsBalance returned XErr=0x{0:x}", request.XErr));

            return response.PointsBalance;
        }

        public static int RewardUSUser1600Points(XblUser user)
        {
            GetPointsBalance(user.Puid);
            OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1600), user,
                (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1600), "");
            return 1600;
        }

        public static int RewardUSUser4000Points(XblUser user)
        {
            GetPointsBalance(user.Puid);
            OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP4000), user,
                (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP4000), "");
            return 4000;
        }

        public static int RewardUSUser1600Points(XeUser user)
        {
            GetPointsBalance(user.UserPuid);
            OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1600), user,
                (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1600), "");
            return 1600;
        }

        public static int RewardUSUser4000Points(XeUser user)
        {
            GetPointsBalance(user.UserPuid);
            OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP4000), user,
                (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP4000), "");
            return 4000;
        }

        public static uint IncreaseUSUserPointsBalance(XblUser user, int pointsDesired)
        {
            string piVisa = AddPaymentInstrumentVisa(user.Puid, 103);

            Offers.PointsOffers [] pointsOffers =
            {
                Offers.PointsOffers.CC5000US,
                Offers.PointsOffers.CC5000US,
                Offers.PointsOffers.CC2000US
            };

            uint [] offerValues =
            {
                5000,
                5000,
                2000
            };

            uint balance = GetPointsBalance(user.Puid);

            int i = 0;
            while (balance < pointsDesired && i < pointsOffers.Length)
            {
                OfferPurchase(Offers.GetPointsOfferId(pointsOffers[i]), user,
                    (uint)PaymentTypeEnum.CreditCard, "", piVisa);

                balance += offerValues[i];
                i++;
            }

            // NOTE: we may exit the loop before reaching pointsDesired--there is a cap on
            // points balance that we abide by

            return GetPointsBalance(user.Puid);
        }

        public static string AddPaymentInstrumentVisa(ulong userPuid, byte country)
        {
            return AddPaymentInstrumentVisa(userPuid, country, HResult.S_OK, false);
        }

        // return null as the PaymentInstrumentId if there is an expection
        //
        public static string AddPaymentInstrumentVisa(ulong userPuid, byte country, uint errorCode, bool injectTimeout)
        {
            XRLXeAddPaymentInstrument request = new XRLXeAddPaymentInstrument();
            XRLXeAddPaymentInstrumentResponse response = new XRLXeAddPaymentInstrumentResponse();

            request.UserPuid = userPuid;
            request.AddressInfo = new AddressInfoData();
            request.AddressInfo.SetDefaultAddress((XeUser.Country)country);
            if (injectTimeout)
                request.CustomHeader = "InjectedScsError:AddPaymentInstrument:10\r\n";

            Global.RO.Info("");
            Global.RO.Info("AddPaymentInstrumentVisa: userPuid = 0x" + userPuid.ToString("x") + ", country = " + country);
            bool result = request.Execute(out response);

            if (errorCode > HResult.S_OK)
            {
                ValueCheck.IsFalse(result, "Request should fail, HResult = 0x" + errorCode.ToString("x"));
                ValueCheck.TestHR("request.XErr", errorCode, request.XErr);
                return null;
            }
            else
            {
                ValueCheck.IsTrue(result, "Request should succeed");
                ValueCheck.TestHR("request.XErr", HResult.S_OK, request.XErr);
                return response.PaymentInstrumentId;
            }
        }

        // return null as the PaymentInstrumentId if there is an expection
        //
        public static string AddPIDirectDebit(ulong userPuid, byte country, uint errorCode, string customHeader)
        {
            XRLXeAddPaymentInstrument request = new XRLXeAddPaymentInstrument();
            XRLXeAddPaymentInstrumentResponse response = new XRLXeAddPaymentInstrumentResponse();

            request.UserPuid = userPuid;
            request.AddressInfo = new AddressInfoData();
            request.AddressInfo.SetDefaultAddress((XeUser.Country)country);

            request.PaymentInstrumentType = (byte)XRLXeAddPaymentInstrument.PaymentInstrumentTypeEnum.DirectDebit;
            DirectDebitRandomizer dd = new DirectDebitRandomizer(Enum.GetName(typeof(XeUser.Country), country));
            dd.Randomize();
            request.DirectDebitInfo = new DirectDebitInfoData();
            request.DirectDebitInfo.AccountHolderName = "Tommy Lee";
            request.DirectDebitInfo.AccountNumber = dd.AccountNumber;
            request.DirectDebitInfo.BankCode = dd.BankCode;
            request.DirectDebitInfo.BranchCode = dd.BranchCode;
            request.DirectDebitInfo.CheckDigits = dd.CheckDigits;

            // set custom header for BIF
            if (!string.IsNullOrEmpty(customHeader))
                request.CustomHeader += customHeader;

            Global.RO.Info("");
            Global.RO.Info("AddPIDirectDebit: userPuid = 0x" + userPuid.ToString("x") + ", country = " + country);
            bool result = request.Execute(out response);

            if (errorCode > HResult.S_OK)
            {
                ValueCheck.IsFalse(result, "Request should fail, HResult = 0x" + errorCode.ToString("x"));
                ValueCheck.TestHR("request.XErr", errorCode, request.XErr);
                return null;
            }
            else
            {
                ValueCheck.IsTrue(result, "Request should succeed");
                ValueCheck.TestHR("request.XErr", HResult.S_OK, request.XErr);
                return response.PaymentInstrumentId;
            }
        }

        // Purchase points bundle offer using credit card.
        // If no payment instrument id is specified, a new payment instrument is added and is returned in the method call
        public static string PurchasePointsBundleCC(ulong userPuid, byte countryId, ushort languageId,
            string customHeader, uint hresult, string paymentInstrumentId, byte piCountry, Offers.PointsOffers pointsOffer, uint schemaVer)
        {
            if (string.IsNullOrEmpty(paymentInstrumentId))
                paymentInstrumentId = XbosOffer.AddPaymentInstrumentVisa(userPuid, piCountry);

            XRLXeOfferPurchase request = new XRLXeOfferPurchase();

            if (schemaVer != 0)
                request.SchemaVersion = schemaVer;

            request.UserPuid = userPuid;
            request.OfferID = Offers.GetPointsOfferId(pointsOffer);
            request.LanguageID = languageId;
            request.CountryID = countryId;
            request.Tier = (byte)UodbWS.GetUserTier(userPuid);
            request.PaymentType = (uint)PaymentTypeEnum.CreditCard;
            request.PaymentInstrumentID = paymentInstrumentId;
            if (!string.IsNullOrEmpty(customHeader))
                request.CustomHeader = customHeader;

            if (hresult != 0)
            {
                if (request.Execute())
                    throw new UnexpectedTestResultException("Expect XRLXeOfferPurchase to fail.");
                if (request.XErr != hresult)
                    throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchase returned XErr=0x{0:x}, but was expecting 0x{1:x}", request.XErr, hresult));
            }
            else
            {
                if (!request.Execute())
                    throw new UnexpectedTestResultException("XRLXeOfferPurchase failed: " + request.GetDumpString());
                if (request.XErr != HResult.S_OK)
                    throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchase returned XErr=0x{0:x}", request.XErr));
            }
            return paymentInstrumentId;
        }

        // add points using token for different countries
        public static int PurchasePoints(XeUser user, byte countryId)
        {
            int points = 0;
            XeUser.Country country = (XeUser.Country)countryId;
            switch (country)
            {
                case XeUser.Country.US:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1600), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1600), "");
                    points = 1600;
                    break;
                case XeUser.Country.AT:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.AU:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1500), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1500), "");
                    points = 1500;
                    break;
                case XeUser.Country.BE:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.CA:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1250), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1250), "");
                    points = 1250;
                    break;
                case XeUser.Country.CH:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.DE:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.DK:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.ES:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.FI:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.FR:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.HK:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1600), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1600), "");
                    points = 1600;
                    break;
                case XeUser.Country.IE:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.IN:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1600), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1600), "");
                    points = 1600;
                    break;
                case XeUser.Country.IT:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.JP:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP3500), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP3500), "");
                    points = 3500;
                    break;
                case XeUser.Country.KR:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1600), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1600), "");
                    points = 1600;
                    break;
                case XeUser.Country.MX:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1500), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1500), "");
                    points = 1500;
                    break;
                case XeUser.Country.NL:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.NO:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.NZ:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1500), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1500), "");
                    points = 1500;
                    break;
                case XeUser.Country.PT: // portugal
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.SE:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                case XeUser.Country.SG:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1600), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1600), "");
                    points = 1600;
                    break;
                case XeUser.Country.TW:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP1600), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP1600), "");
                    points = 1600;
                    break;
                case XeUser.Country.GB:
                    XbosOffer.OfferPurchase(Offers.GetPointsOfferId(Offers.PointsOffers.PP2100), user,
                        (uint)PaymentTypeEnum.Token, Offers.GetPointsOfferVoucherCode(Offers.PointsOffers.PP2100), "");
                    points = 2100;
                    break;
                default:
                    // for the other countries, purchase 500 points using CC
                    // do twice, so we get 1000 points
                    Global.RO.Info("Add 1000 pts by purchasing CC 500 pts twice.");
                    string pi = XbosOffer.PurchasePointsBundleCC(user.UserPuid, user.CountryId, user.LanguageId, null, 
                        HResult.S_OK, null, user.CountryId, Offers.PointsOffers.CC500US, 0);
                    XbosOffer.PurchasePointsBundleCC(user.UserPuid, user.CountryId, user.LanguageId, null,
                        HResult.S_OK, pi, user.CountryId, Offers.PointsOffers.CC500US, 0);
                    points = 1000;
                    break;
            }
            Global.RO.Info("PurchasePoints " + points + " for country: " + countryId);
            return points;
        }
    }

    public class XbosContentReferralLocation
    {
        public ushort Rank = 1;   // 1 based
        public string Xrl = "http://www.example.com/xbosdownload.xui";
    }

    /// <summary>
    /// Content class for Uodb loading purpose
    /// </summary>
    public class XbosContent
    {

        public byte[] ContentId;
        public byte[] SymKey;
        public byte[] PublicKey;
        public XbosContentReferralLocation[] Locations;
        public int PackageSize;
        public int InstallSize;

        public XbosContent(byte[] contentId, string contentXrl)
        {
            SetDefaults();
            contentId.CopyTo(this.ContentId, 0);
            this.Locations[0].Xrl = contentXrl;
        }

        public XbosContent()
        {
            SetDefaults();
        }

        private void SetDefaults()
        {
            Random r = new Random((int)DateTime.UtcNow.Ticks);
            ContentId = new byte[20];
            SymKey = new byte[16];
            PublicKey = new byte[284];
            r.NextBytes(ContentId);
            r.NextBytes(SymKey);
            r.NextBytes(PublicKey);
            Locations = new XbosContentReferralLocation[1];
            Locations[0] = new XbosContentReferralLocation();
            Locations[0].Xrl = Locations[0].Xrl + "?0x" + ContentOfferLoader.ByteString(ContentId); // make contentId part of the Xrl
            PackageSize = 2000;
            InstallSize = 1000;
        }

        public bool Create(byte[] contentId, string contentXrl)
        {
            contentId.CopyTo(this.ContentId, 0);
            this.Locations[0].Xrl = contentXrl;
            return Create();
        }

        public bool Create()
        {
            ContentOfferLoader.AddContent(ContentId, InstallSize, PackageSize, SymKey, PublicKey);
            for (int i = 0; i < Locations.GetLength(0); i++)
            {
                ContentOfferLoader.AddContentLocations(ContentId, Locations[i].Rank, Locations[i].Xrl);
            }
            return true;
        }
    }



    /// <summary>
    /// Subscription class for loading as well as knowing the expected output of
    /// requests.  Subscriptions are non-content offers--similar but less complex.
    /// One day the two should inherit from each other.
    ///
    /// This code has NOT BEEN TESTED yet.  It is put on hold while other items take precedence.
    /// </summary>
    public class XbosSubscription
    {
        public uint TitleId;
        public uint TierId;
        public ulong OfferId;
        public int BitFilter;
        public int OfferType;
        public string FriendlyName;
        public bool Cancelable;
        public string BillingComponentID;
        public uint PolicyFlags;
        public ushort GlobalOfferDetails;


        public int [] Countries = {103}; //used in setting regions.  To make a different set, modify
        public ArrayList Regions;        //this and call SetDefaultRegions.



        public int [] CultureIds = {1033}; //used in setting Cultures.  To make a different set, modify
        public ArrayList Cultures;         //this and call SetDefaultCultures.

        public class OfferCultureDetail {
            public int CultureId;
            public string Name;
            public string SellText;

            public OfferCultureDetail(int CultureId) {
                this.CultureId = CultureId;
                this.Name = "Xbos Subscription Test--" + "_" + CultureId; //would be nice to work
                                                                          //OfferId into this string
                this.SellText = this.Name + "_SellText";
            }

            public OfferCultureDetail(int CultureId, string Name, string SellText) {
                this.CultureId = CultureId;
                this.Name = Name;
                this.SellText = SellText;
            }

            public void AddToDB(ulong GivenOfferId) {
                ContentOfferLoader.AddOfferCultureDetails(GivenOfferId, CultureId, Name, SellText);
            }
        }


        public class SubscriptionOfferRegion {
            public byte CountryId = 103;
            public int TierRequired = 0;
            public int PaymentType = (int)PaymentTypeEnum.CreditCard;
            public DateTime StartDate = DateTime.UtcNow.AddYears(-2);
            public DateTime EndDate = DateTime.UtcNow.AddYears(2);
            public string Boid = "";
            public int PriceWhole = 0;
            public int PriceFractional = 0;
            public ushort OfferDetails = 0;

            public SubscriptionOfferRegion() {
            }

            public void AddToDB(ulong OfferId) {

                ContentOfferLoader.AddOfferRegion(OfferId, CountryId, TierRequired, PaymentType,
                                                  StartDate, EndDate, Boid, PriceWhole,
                                                  PriceFractional, OfferDetails);
            }

        }


        public XbosSubscription() {
            SetDefaults();
            SetDefaultRegions();
            SetDefaultCultures();
        }

        public void SetDefaults() {
            TitleId = 0xfffe07d1;
            TierId = 6;
            OfferId = 0xfffe07d18000001B; //get these cleared by Mei-Mei
            BitFilter = -1;
            OfferType = (int)OfferingTypeEnum.Subscription;
            FriendlyName = "Xbos Subscription Test";
            Cancelable = false;//??
            BillingComponentID = "";//?  dropped?
            PolicyFlags = (int)OfferPolicies.PerMachineRights;
            GlobalOfferDetails = 0;

            Cultures = new ArrayList();

            Regions = new ArrayList();
        }

        public void SetDefaultRegions() {
            int [] tierList = {0,3,6};  //tiers involved.
            foreach (int Country in Countries) {
                foreach (int tier in tierList ) {
                    SubscriptionOfferRegion Region = new SubscriptionOfferRegion();
                    Region.TierRequired = tier;
                    Region.PriceWhole = tier;  //just to provide some nice test data.
                    Region.PriceFractional = tier; //same here.  $0.00, $3.03, $6.06.
                    Regions.Add(Region);
                }
            }
        }

        public void SetDefaultCultures() {
            foreach(int CultureId in CultureIds) {
                OfferCultureDetail NewCulture = new OfferCultureDetail(CultureId);
                Cultures.Add(NewCulture);
            }
        }

        //Add this XbosSubscription to the DB
        public void InsertLiveSubscription() {
            ContentOfferLoader.AddLiveSubscriptionOffer(TitleId, TierId, OfferId,
                                                         BitFilter, OfferType,
                                                         FriendlyName, Cancelable,
                                                         BillingComponentID, PolicyFlags,
                                                        GlobalOfferDetails, 2);  //2==Xenon subs
            //add cultures
            foreach (OfferCultureDetail Culture in Cultures) {
                Culture.AddToDB(OfferId);
            }
            //add regions
            foreach (SubscriptionOfferRegion Region in Regions) {
                Region.AddToDB(OfferId);
            }
        }

        //Remove this XbosSubscription from the DB.  NOTE--this calls a cleaning sproc that does not
        //remove existing subscriptions from the t_subscriptions table.
        public void CleanLiveSubscription() {
            ContentOfferLoader.CleanOffers(OfferId);
        }

    }

}
