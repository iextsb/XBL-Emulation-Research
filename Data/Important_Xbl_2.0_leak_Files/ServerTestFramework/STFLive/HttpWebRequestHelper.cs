using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;

using xonline.common.service;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
namespace ServerTestFramework.LiveService
{

    public static class HttpWebRequestHelper
    {
        /// <summary>
        /// Creates a HttpWebRequest instance and synchronously writes to the RequestStream
        /// </summary>
        /// <param name="scheme">Scheme (http, https)</param>
        /// <param name="host">HostName</param>
        /// <param name="port">Port NUmber</param>
        /// <param name="path">Uri Path</param>
        /// <param name="queryString">Uri QueryString</param>
        /// <param name="contentType">ContentType header value</param>
        /// <param name="content">Content</param>
        /// <param name="method">Http Method</param>
        /// <param name="headers">Additional Headers to add</param>
        /// <returns>HttpWebRequest instance</returns>
        public static HttpWebRequest Prepare(string scheme, string host, int port, string path,string queryString, string contentType, byte[] content, string method, Dictionary<string, string> headers)
        {
            UriBuilder uriBuilder = new UriBuilder(scheme, host, port, path);
            if (String.IsNullOrEmpty(queryString) == false)
            {
                uriBuilder.Query = queryString;
            }
            return Prepare(uriBuilder.Uri, contentType, content, method, headers);
        }
        /// <summary>
        /// Creates a HttpWebRequest instance and synchronously writes to the RequestStream
        /// </summary>
        /// <param name="uri">Requst Uri</param>
        /// <param name="contentType">ContentType header value</param>
        /// <param name="content">Content</param>
        /// <param name="method">Http Method</param>
        /// <param name="headers">Additional Headers to add</param>
        /// <returns>HttpWebRequest instance</returns>
        public static HttpWebRequest Prepare(Uri uri, string contentType, byte[] content, string method, Dictionary<string, string> headers)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = method;

            if (headers != null)
            {
                foreach (var key in headers.Keys)
                {
                    request.Headers.Add(key, headers[key]);
                }
            }

            if (content != null && content.Length > 0)
            {
                request.ContentType = contentType;
                request.ContentLength = content.Length;
                using (var requestStream = request.GetRequestStream())
                {
                    requestStream.Write(content, 0, content.Length);
                }
            }

            return request;
        }
        /// <summary>
        /// Execute a HttpRequest and return a response
        /// </summary>
        /// <param name="request">WebRequest</param>
        /// <returns>Response</returns>
        public static HttpWebResponse Execute(HttpWebRequest request)
        {
            var callback = ServicePointManager.ServerCertificateValidationCallback;
            ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CertValidator);
            HttpWebResponse response = null;
            try
            {
                response = (HttpWebResponse)request.GetResponse();
            }
            catch (WebException webEx)
            {
                response = (HttpWebResponse)webEx.Response;
            }
            ServicePointManager.ServerCertificateValidationCallback = callback;
            return response;
        }
        /// <summary>
        /// Creates a HttpWebRequest instance and synchronously writes to the RequestStream, synchrously executes.  Caller is responsible for closing Response
        /// </summary>
        /// <param name="scheme">Scheme (http, https)</param>
        /// <param name="host">HostName</param>
        /// <param name="port">Port NUmber</param>
        /// <param name="path">Uri Path</param>
        /// <param name="queryString">Uri QueryString</param>
        /// <param name="contentType">ContentType header value</param>
        /// <param name="content">Content</param>
        /// <param name="method">Http Method</param>
        /// <param name="headers">Additional Headers to add</param>
        /// <returns>HttpWebResponse instance</returns>
        public static HttpWebResponse PrepareAndExecute(string scheme, string host, int port, string path, string queryString, string contentType, byte[] content, string method, Dictionary<string, string> headers)
        {
            var request = Prepare(scheme, host, port, path, queryString ,contentType, content, method, headers);
            return Execute(request);
        }
        private static bool CertValidator(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
        {
            return true;
        }
    }
}