using System;
using System.IO;
using System.Net;
using System.Text;
using System.Reflection;
using System.Collections.Generic;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using ServerTestFramework.STS;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    public class XlfsWebRequest
    {
        public HttpWebRequest Request { get; protected set; }
        public HttpWebResponse Response { get; protected set; }

        public HttpStatusCode HttpStatus { get; protected set; }
        public WebExceptionStatus WebStatus { get; protected set; }
        public Exception RequestException { get; protected set; }
        public DateTime DateTimeOfExecute { get; protected set; }

        public Dictionary<String, String> CustomHeaders = new Dictionary<String, String>();
        public List<String> CustomQueryParams = new List<String>();

        protected static Uri XlfsServer { get { return XlfsConfiguration.XlfsFdUri; } }
        protected static Uri XlfsAdminServer { get { return XlfsConfiguration.XlfsAdminFdUri; } }
        protected static Uri XlfsTestServer { get { return XlfsConfiguration.XlfsTestFdUri; } }

        protected virtual String RequestMethod { get { return HttpMethod.Get; } }
        protected virtual String MethodName { get; set; }
        protected virtual String QueryString { get; set; }

        private GetSecurityTokenParameters samlParameters;
        public GetSecurityTokenParameters SamlParameters
        {
            get { return samlParameters; }
            set
            {
                if (value == null)
                {
                    samlParameters = null;
                    SecurityToken = null;
                }
                else
                {
                    samlParameters = new GetSecurityTokenParameters(value);
                    SecurityToken = SamlTokenUtil.GetSecurityToken(samlParameters);
                }
            }
        }

        [HttpHeaderParameter("X-Authorization", "XBL1.0 x")]
        public string SecurityToken { get; set; }

        protected X509Certificate2 requestCertificate;
        public String RequestCertificate
        {
            get { return (requestCertificate == null) ? "" : requestCertificate.Subject; }
            set
            {
                if (value != null)
                {
                    requestCertificate = GetCertificateBySubjectName(value, true);
                    if (requestCertificate == null)
                    {
                        Global.RO.Warn("Unable to find certificate {0}.  No certificate is being used by request.", value);
                    }
                }
                else
                {
                    requestCertificate = null;
                }
            }
        }

        public virtual bool Execute()
        {
            return Execute(XlfsServer);
        }

        public virtual bool Execute(String baseUri)
        {
            return Execute(new Uri(baseUri));
        }

        public virtual bool Execute(Uri baseUri)
        {
            RequestException = null;

            try
            {
                if (samlParameters != null)
                {
                    SecurityToken = SamlTokenUtil.GetSecurityToken(samlParameters);
                }

                Dictionary<String, String> headers = new Dictionary<String, String>(CustomHeaders);
                List<String> queryParameters = new List<String>(CustomQueryParams);

                Type t = GetType();
                PropertyInfo[] mis = t.GetProperties(BindingFlags.Public | BindingFlags.Instance);// | BindingFlags.GetField | BindingFlags.GetProperty);
                foreach (PropertyInfo mi in mis)
                {
                    // Get the value of the property
                    Object value = mi.GetValue(this, null);

                    // Check if it's a header
                    object[] headerParams = mi.GetCustomAttributes(typeof(HttpHeaderParameterAttribute), true);
                    if (headerParams.Length > 0)
                    {
                        HttpHeaderParameterAttribute headerParam = (HttpHeaderParameterAttribute)headerParams[0];
                        if (value == null && !headerParam.Required)
                        {
                            continue;
                        }
                        headers.Add(headerParam.Name, headerParam.GenerateParamString(value));
                    }

                    // Check if it's a query param
                    object[] queryParams = mi.GetCustomAttributes(typeof(HttpQueryParameterAttribute), true);
                    if (queryParams.Length > 0)
                    {
                        HttpQueryParameterAttribute queryParam = (HttpQueryParameterAttribute)queryParams[0];
                        if (value == null && !queryParam.Required)
                        {
                            continue;
                        }
                        queryParameters.Add(queryParam.GenerateParamString(value));
                    }
                }

                UriBuilder ub = new UriBuilder(baseUri);
                ub.Path = MethodName;
                ub.Query = String.Join("&", queryParameters.ToArray());

                Request = (HttpWebRequest)WebRequest.Create(ub.Uri);
                Request.Method = RequestMethod;

                foreach (String headerName in headers.Keys)
                {
                    Request.Headers.Add(headerName, headers[headerName]);
                }

                if (ub.Scheme == "https" && requestCertificate != null)
                {
                    Request.UseDefaultCredentials = false;
                    Request.AuthenticationLevel = AuthenticationLevel.MutualAuthRequired;
                    Request.ClientCertificates.Add(requestCertificate);
                }

                //Request.Headers.Add("X-Authorization", "x=" + securityToken);

                if (Request.Method == HttpMethod.Post)
                {
                    // Write the request body
                    WriteRequest(Request);
                }

                using (Response = (HttpWebResponse)Request.GetResponse())
                {
                    DateTimeOfExecute = DateTime.UtcNow;
                    ProcessResponse(Response);
                    Response.Close();
                }
            }
            catch (WebException we)
            {
                WebStatus = we.Status;
                HttpWebResponse r = we.Response as HttpWebResponse;
                if (r != null)
                {
                    HttpStatus = r.StatusCode;
                }

                RequestException = we;
            }

            return RequestException == null;
        }

        /// <summary>
        /// Retrieve a certificate from based on it's subject name
        /// </summary>
        /// <param name="certSubject">The subject name of the certificate to find</param>
        /// <param name="privateKeyRequired">If true, the certificate must have a private key</param>
        /// <returns>An instance of the certificate with the requested subject</returns>
        /// <remarks>
        /// This method checks in the CurrentUser store for the certificate.  If
        /// it's not found, it will check the LocalMachine store.
        /// </remarks>
        protected X509Certificate2 GetCertificateBySubjectName(string certSubject, bool privateKeyRequired)
        {
            X509Certificate2 certificate;

            // Look for the certificate in the user store
            certificate = GetCertificateBySubjectName(certSubject, privateKeyRequired, StoreLocation.CurrentUser);
            if(certificate == null)
            {
                // If it's not found, check the machine store
                certificate = GetCertificateBySubjectName(certSubject, privateKeyRequired, StoreLocation.LocalMachine);
            }

            return certificate;
        }

        /// <summary>
        /// Retrieve a certificate from the specified certificate store based on
        /// it's subject name
        /// </summary>
        /// <param name="certSubject">The subject name of the certificate to find</param>
        /// <param name="privateKeyRequired">If true, the certificate must have a private key</param>
        /// <returns>An instance of the certificate with the requested subject</returns>
        protected X509Certificate2 GetCertificateBySubjectName(String certSubject, bool privateKeyRequired, StoreLocation storeLocation)
        {
            X509Certificate2Collection matches;
            X509Store store = new X509Store(StoreName.My, storeLocation);
            store.Open(OpenFlags.ReadOnly);

            try
            {
                matches = store.Certificates.Find(X509FindType.FindBySubjectName, certSubject, false);
            }
            finally
            {
                store.Close();
            }

            if (matches == null || matches.Count == 0)
            {
                return null;
            }
            else if (matches.Count > 1)
            {
                Global.RO.Warn("More than 1 certificate found for Subject Name {0}.  Using first certificate.", certSubject);
            }

            X509Certificate2 certificate = matches[0];
            if (privateKeyRequired && certificate.HasPrivateKey == false)
            {
                return null;
            }

            return certificate;
        }

        protected virtual void WriteRequest(HttpWebRequest request) { request.ContentLength = 0; }

        protected virtual void ProcessResponse(HttpWebResponse response) { }

        public string GetExceptionString()
        {
            string errorString = RequestException.ToString();

            if ((RequestException.GetType() == typeof(WebException))
                && (Response != null))
            {
                WebException we = (WebException)RequestException;

                Stream responseStream = we.Response.GetResponseStream();

                byte[] responseBuffer = new byte[responseStream.Length];
                responseStream.Read(responseBuffer, 0, (int)responseStream.Length);

                UTF8Encoding utf8Encoding = new UTF8Encoding();
                errorString = utf8Encoding.GetString(responseBuffer);
            }
            return errorString;
        }

        // Argh, why isn't there an IParseable interface!?
        public static DateTime ParseDateTimeOrDefault(String inputString)
        {
            DateTime result;
            DateTime.TryParse(inputString, out result);
            return result;
        }

        public static Int32 ParseInt32OrDefault(String inputString)
        {
            Int32 result;
            Int32.TryParse(inputString, out result);
            return result;
        }

        public static Int64 ParseInt64OrDefault(String inputString)
        {
            Int64 result;
            Int64.TryParse(inputString, out result);
            return result;
        }
    }
}
