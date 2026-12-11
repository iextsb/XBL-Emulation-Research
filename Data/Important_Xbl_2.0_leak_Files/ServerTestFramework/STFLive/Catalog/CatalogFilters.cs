using System;
using System.Collections.Generic;
using System.Text;
using StringPair = System.Collections.Generic.KeyValuePair<string, string>;

namespace ServerTestFramework.LiveService.Catalog
{
    public enum Store : int
    {
        Xbox360 = 1,
        PC = 2,
        Zune = 3
    }

    public enum DetailView : int
    {
        IdOnly = 1,
        Minimum = 2,
        Full = 3
    }

    public enum OfferFilterLevel : int
    {
        All = 1,
        WithOffers = 2
    }

    public enum OrderDirection : int
    {
        Ascending = 1,
        Descending = 2
    }

    public enum OrderMediaBy : int
    {
        Name = 1,               // Name of media
        ReleaseDate = 2,        // Date media was released
        AvailabilityDate = 3,   // Date media was made available in the catalog
        DownloadCount = 4,      // Order by number of downloads when applicable
        PurchaseCount = 5,      // Order by number of purchases when applicable
        PlayCount = 6,          // Order by number of times the item was played when applicable (not user specific count)
        IndustryRating = 7,     // Order by a provider/metadata rating when applicable
        UserRating = 8,         // Order by user specified rating when applicable
        UserRatingCount = 9     // Order by number of user ratings
    }

    public enum OrderMediaOffersBy : int
    {
        Name = 1,               // Name of media
        StartDate = 2,          // Offer Start Date
        ReleaseDate = 3,        // Date media was visible
        AvailabilityDate = 4,   // Date media was made available in the catalog
        DownloadCount = 5,      // Order by number of downloads when applicable
        PurchaseCount = 6       // Order by number of purchases when applicable
    }

    /// <summary>
    /// Used to specify the media relationship type.
    /// </summary>
    public enum MediaRelationshipType : int
    {
        EquivalentWorldwideGameTitle = 1,   // Used to link worldwide games that have different titleIDs in different regions
        MediaToAssociatedDownload = 2,      // Downloads which should show up under a media
        GameTrialToFullGame = 3,            // Trial Game to a Full Game
        VideoTrailerToGameTitle = 4,        // Video Trailers for a Game Title
        GameContentPreviewToFullGameContent = 5,    // Preview Offers
        SeriesToSeason = 6,                 // TV Episodic Seasons under TV Episodic Series.
        SeriesToEpisode = 7,                // TV Episodes to a Series where there is no season, e.g. Daily Show, Academy Awards etc.
        SeasonToEpisode = 8,                // TV Episodes under TV Seasons.
        VideoToPoster = 11,                 // Relationship between a Video and Image of a poster
        SeriesToBackgroundImage = 12,       // Relates a series to a background image
        SeasonToPoster = 13,                // Relationship between a Season and Image of a poster
        MediaToRole = 14,                   // Represents the relationship between media and a contributor
        MediaToImage = 15                   // Represents the relationship between media and image
    }
    
    /// <summary>
    /// TestConnection Filter
    /// </summary>
    public class TestConnectionFilter : FilterBase
    {
        [WebRequestParam("inputMessage", WebRequestParamType.StandAlone)]
        public string Message;

        public TestConnectionFilter(string message)
        {
            Message = message;
        }
    }

    //
    // QUERY
    //
    public class FindCategoriesFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindCategories";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("CategorySystemId", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 CategorySystemId;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds can be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;
    }

    public class FindCategoriesZuneFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindCategoriesZune";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("CategorySystemId", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 CategorySystemId;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds can be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;
    }

    public class FindContributorsFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindContributors";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// Up to 256 MediaIds can be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("ContributorLimit", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 ContributorLimit;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;
    }

    public class FindFeaturedPodcastsFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindFeaturedPodcasts";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;


        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("CollectionId", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String CollectionId;

    }

    public class FindGameOffersFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindGameOffers";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Optional.
        /// Up to 256 OfferIds may be specified.
        /// </summary>
        [WebRequestParam("OfferIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> OfferIds;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Optional.
        /// Up to 64 UserTypes may be specified.
        /// </summary>
        [WebRequestParam("UserTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> UserTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;


        /// <summary>
        /// Optional.
        /// Up to 64 TitleFilters may be specified.
        /// </summary>
        [WebRequestParam("TitleFilters", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<String> TitleFilters;


        /// <summary>
        /// Optional.
        /// Up to 64 ImageTypeIds may be specified.
        /// </summary>
        [WebRequestParam("ImageTypeIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageTypeIds;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageFormats may be specified.
        /// </summary>
        [WebRequestParam("ImageFormats", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageFormats;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageSizes may be specified.
        /// </summary>
        [WebRequestParam("ImageSizes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageSizes;


        /// <summary>
        /// Optional.
        /// Up to 64 Relations may be specified.
        /// </summary>
        [WebRequestParam("Relations", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> Relations;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;

    }

    public class FindGamesFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindGames";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Optional.
        /// </summary>
        //[WebRequestParam("ExternalId", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        //public String ExternalId;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Optional.
        /// Up to 64 UserTypes may be specified.
        /// </summary>
        [WebRequestParam("UserTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> UserTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// Up to 64 TitleFilters may be specified.
        /// </summary>
        [WebRequestParam("TitleFilters", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<String> TitleFilters;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("OfferTargetMediaTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> OfferTargetMediaTypes;


        /// <summary>
        /// Optional.
        /// Up to 64 ImageTypeIds may be specified.
        /// </summary>
        [WebRequestParam("ImageTypeIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageTypeIds;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageFormats may be specified.
        /// </summary>
        [WebRequestParam("ImageFormats", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageFormats;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageSizes may be specified.
        /// </summary>
        [WebRequestParam("ImageSizes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageSizes;


        /// <summary>
        /// Optional.
        /// Up to 64 Relations may be specified.
        /// </summary>
        [WebRequestParam("Relations", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> Relations;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;

    }

    public class FindGamesFTSFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindGamesFTS";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Query", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Query;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("RankingType", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 RankingType;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("ExternalId", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public String ExternalId;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Optional.
        /// Up to 64 UserTypes may be specified.
        /// </summary>
        [WebRequestParam("UserTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> UserTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;

    }

    public class FindImagesFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindImages";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageFormats may be specified.
        /// </summary>
        [WebRequestParam("ImageFormats", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageFormats;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageSizes may be specified.
        /// </summary>
        [WebRequestParam("ImageSizes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageSizes;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OrderDirection = -1;
    }

    public class FindMediaFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindMedia";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Optional.
        /// Up to 64 UserTypes may be specified.
        /// </summary>
        [WebRequestParam("UserTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> UserTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;

    }

    public class FindMediaFTSFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindMediaFTS";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Query", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Query;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("RankingType", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 RankingType;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Optional.
        /// Up to 64 UserTypes may be specified.
        /// </summary>
        [WebRequestParam("UserTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> UserTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;

    }

    public class FindMediaOffersFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindMediaOffers";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Optional.
        /// Up to 256 OfferIds may be specified.
        /// </summary>
        [WebRequestParam("OfferIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> OfferIds;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Optional.
        /// Up to 64 UserTypes may be specified.
        /// </summary>
        [WebRequestParam("UserTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> UserTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;


        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OtherIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public String OtherIds;
    }

    public class FindPodcastsFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindPodcasts";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;


        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaUrls may be specified.
        /// </summary>
        [WebRequestParam("MediaUrls", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<String> MediaUrls;


        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaUrls may be specified.
        /// </summary>
        [WebRequestParam("TitleFilters", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<String> TitleFilters;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("PodcastType", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public int PodcastType;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OrderDirection = -1;
    }

    public class FindPodcastsFTSFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindPodcastsFTS";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Query", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Query;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("RankingType", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 RankingType;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaUrls may be specified.
        /// </summary>
        [WebRequestParam("MediaUrls", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<String> MediaUrls;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OrderDirection = -1;

    }

    public class FindRelatedMediaFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindRelatedMedia";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Required.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Required.
        /// Up to 64 MediaRelationshipTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaRelationshipTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaRelationshipTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OrderDirection = -1;
    }

    public class FindVideoOffersFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindVideoOffers";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Optional.
        /// Up to 256 OfferIds may be specified.
        /// </summary>
        [WebRequestParam("OfferIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> OfferIds;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Optional.
        /// Up to 64 UserTypes may be specified.
        /// </summary>
        [WebRequestParam("UserTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> UserTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageTypeIds may be specified.
        /// </summary>
        [WebRequestParam("ImageTypeIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageTypeIds;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageFormats may be specified.
        /// </summary>
        [WebRequestParam("ImageFormats", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageFormats;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageSizes may be specified.
        /// </summary>
        [WebRequestParam("ImageSizes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageSizes;

        /// <summary>
        /// Optional.
        /// Up to 64 TitleFilters may be specified.
        /// </summary>
        [WebRequestParam("TitleFilters", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<String> TitleFilters;

        /// <summary>
        /// Optional.
        /// Up to 64 Relations may be specified.
        /// </summary>
        [WebRequestParam("Relations", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> Relations;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;

    }

    public class FindVideosFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindVideos";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Optional.
        /// Up to 256 MediaIds may be specified.
        /// </summary>
        [WebRequestParam("MediaIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Guid> MediaIds;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Optional.
        /// Up to 64 UserTypes may be specified.
        /// </summary>
        [WebRequestParam("UserTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> UserTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;


        /// <summary>
        /// Optional.
        /// Up to 64 ImageTypeIds may be specified.
        /// </summary>
        [WebRequestParam("ImageTypeIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageTypeIds;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageFormats may be specified.
        /// </summary>
        [WebRequestParam("ImageFormats", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageFormats;

        /// <summary>
        /// Optional.
        /// Up to 64 ImageSizes may be specified.
        /// </summary>
        [WebRequestParam("ImageSizes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> ImageSizes;

        /// <summary>
        /// Optional.
        /// Up to 64 TitleFilters may be specified.
        /// </summary>
        [WebRequestParam("TitleFilters", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<String> TitleFilters;

        /// <summary>
        /// Optional.
        /// Up to 64 Relations may be specified.
        /// </summary>
        [WebRequestParam("Relations", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> Relations;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("VideoFilter", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 VideoFilter;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;

    }

    public class FindVideosFTSFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "FindVideosFTS";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Query", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Query;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("RankingType", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 RankingType;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Locale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String Locale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("LegalLocale", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String LegalLocale;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("Store", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 Store;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageSize", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageSize;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PageNum", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 PageNum;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("DetailView", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 DetailView;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("OfferFilterLevel", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 OfferFilterLevel;

        /// <summary>
        /// Optional.
        /// Up to 64 RatingIds may be specified.
        /// </summary>
        [WebRequestParam("RatingIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> RatingIds;

        /// <summary>
        /// Optional.
        /// Up to 64 UserTypes may be specified.
        /// </summary>
        [WebRequestParam("UserTypes", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> UserTypes;

        /// <summary>
        /// Required.
        /// Up to 64 MediaTypes may be specified.
        /// </summary>
        [WebRequestParam("MediaTypes", WebRequestParamType.NameValuePair, Requirement.Required)]
        public List<Int32> MediaTypes;

        /// <summary>
        /// Optional.
        /// Up to 64 CategoryIds may be specified.
        /// </summary>
        [WebRequestParam("CategoryIds", WebRequestParamType.NameValuePair, Requirement.Optional, null)]
        public List<Int32> CategoryIds;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderBy", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderBy = -1;

        /// <summary>
        /// Optional.
        /// </summary>
        [WebRequestParam("OrderDirection", WebRequestParamType.NameValuePair, Requirement.Optional, "-1")]
        public Int32 OrderDirection = -1;

    }

    public class ReportConcernFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "ReportConcern";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("MediaId", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Guid MediaId;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("ConcernId", WebRequestParamType.NameValuePair, Requirement.Required)]
        public Int32 ConcernId;

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("ConcernText", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String ConcernText;
    }

    public class SubmitPodcastFilter : FilterBase
    {
        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("methodName", WebRequestParamType.StandAlone, Requirement.Required)]
        public String methodName = "SubmitPodcast";

        /// <summary>
        /// Required.
        /// </summary>
        [WebRequestParam("PodcastUrl", WebRequestParamType.NameValuePair, Requirement.Required)]
        public String PodcastUrl;
    }
}
