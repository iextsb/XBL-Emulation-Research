using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.LiveService.Billing.WebBilling;
using System.Net;
using xonline.common.config;
using System.IO;

namespace ServerTestFramework.LiveService.Catalog
{
    /// <summary>
    /// A basic query request class that can accept a filter
    /// </summary>
    public class QueryRequest : CatalogRequest
    {
        public static class QueryMethod
        {
            public const string FindCategories = "FindCategories";
            public const string FindCategoriesZune = "FindCategoriesZune";
            public const string FindContributors = "FindContributors";
            public const string FindFeaturedPodcasts = "FindFeaturedPodcasts";
            public const string FindGameOffers = "FindGameOffers";
            public const string FindGames = "FindGames";
            public const string FindGamesFTS = "FindGamesFTS";
            public const string FindImages = "FindImages";
            public const string FindMedia = "FindMedia";
            public const string FindMediaFTS = "FindMediaFTS";
            public const string FindMediaOffers = "FindMediaOffers";
            public const string FindPodcasts = "FindPodcasts";
            public const string FindPodcastsFTS = "FindPodcastsFTS";
            public const string FindRelatedMedia = "FindRelatedMedia";
            public const string FindVideoOffers = "FindVideoOffers";
            public const string FindVideos = "FindVideos";
            public const string FindVideosFTS = "FindVideosFTS";
            public const string ReportConcern = "ReportConcern";
            public const string SubmitPodcast = "SubmitPodcast";
        }

        /// <summary>
        /// Creates a query request with the given filter, and uses the filter name
        /// as the method name
        /// </summary>
        /// <param name="filter">The filter to create the request with</param>
        public QueryRequest(FilterBase filter)
            : base(CatalogOperation.Query, filter)
        { }
    }

    /// <summary>
    /// A generic query request type that uses a filter of the given type
    /// </summary>
    /// <typeparam name="FilterType">The type of filter to use for the request</typeparam>
    public class QueryRequest<FilterType> : QueryRequest
        where FilterType : FilterBase, new()
    {
        /// <summary>
        /// Provides access to a strongly typed version of the filter for this request
        /// </summary>
        public FilterType Filter
        {
            get { return BaseFilter as FilterType; }
        }

        /// <summary>
        /// Creates a query request with a filter of the type provided 
        /// and uses the FilterName as the methodName parameter
        /// </summary>
        public QueryRequest()
            : base(new FilterType())
        { }
    }
}
