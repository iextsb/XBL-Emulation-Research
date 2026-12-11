using System;
using System.Collections.Specialized;
using System.Text;
using System.Web;

namespace ServerTestFramework.LiveService.Vortex
{
    public class VortexWeb : VortexHTTPString
    {
        NameValueCollection _headers = new NameValueCollection();

        /// <summary>
        /// The cookie string that will be added to the request headers
        /// </summary>
        public string Cookie
        {
            set;
            get;
        }

        /// <summary>
        /// This is the expected string the system will check for validation
        /// </summary>
        public string ExpectedString
        {
            get;
            set;
        }

        /// <summary>
        /// Collection of Headers to add to request
        /// </summary>
        public NameValueCollection Headers
        {
            get
            {
                return _headers;
            }
            set
            {
                _headers = value;
            }
        }

        public VortexWeb(string url)
            : base(url)
        {
        }

        public bool  CompareExpectedVsReceived(string generatedPayload, string serverPayload)
        {   
            return serverPayload == generatedPayload;
        }

        public override bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            return CompareExpectedVsReceived((string)generatedPayload, (string)serverPayload);
        }

        /// <summary>
        /// Generates the query string from the parameters added with AddUpdateParameter or returns the
        /// custom querystring if set.
        /// </summary>
        /// <returns>QueryString that was built</returns>
        public override string BuildQueryString()
        {
            if (!String.IsNullOrEmpty(CustomQS))
                return CustomQS;
            
            StringBuilder queryString = new StringBuilder("?");

            foreach (string index in parameters.Keys)
            {
                if (!filteredParams.ContainsKey(index) || filteredParams[index] == false)
                    queryString.AppendFormat("&{0}={1}", index, HttpUtility.UrlEncode(parameters[index]));
            }

            if (queryString.Length != 1)
                queryString.Remove(1, 1); //Remove the first & at index 1        

            return queryString.ToString();
        }
        
        /// <summary>
        /// For now, we aren't going to parse the whole thing.  Perhaps never.
        /// This is just going to return the ExpectedString Property
        /// </summary>
        /// <returns></returns>
        public override string GenerateExpectedResult()
        {
            return ExpectedString;
        }

        /// <summary>
        /// Override to send a request with the cookie header
        /// </summary>
        protected override void SendRequestInternal()
        {
            String reqUrl = GetRequestURL();
            reqTime = DateTime.Now;

            string content = BuildContent();

            _headers.Add("Cookie", Cookie);

            VortexUtil.PostRequest(reqUrl, method, VortexUtil.StringToBytes(content), fKeepAlive, _headers);
        }
    }
}