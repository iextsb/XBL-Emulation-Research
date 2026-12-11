using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.TestFdXsts;

namespace ServerTestFramework.LiveService.TestFdXsts.Soap
{
    public class SoapParseException: System.Exception
    {
        public SoapParseException(string message): base(message)
        {
        }
    }

    internal class SoapParameters: System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>>
    {
    };

    internal class SoapHttpClient
    {
        internal static HttpClient.Request BuildRequest(string service, string api, SoapParameters soapParams, string []additionalHeaders, System.Net.IPEndPoint endpoint)
        {
            HttpClient.Request request=new HttpClient.Request();
            request.URI="/testfdxstssoap/"+service+".asmx";

            //add any extra headers
            request.OtherHeaders.AddLast("Content-Type: text/xml"); //XrlScan requires a content type to be set
            if (additionalHeaders!=null)
            {
                foreach (string h in additionalHeaders)
                {
                    if (h!=null)
                    {
                        request.OtherHeaders.AddLast(h);
                    }
                }
            }

            //build soap blob
            string soapBlob="<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n"+
                                "<soap12:Envelope xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns:soap12=\"http://www.w3.org/2003/05/soap-envelope\">\r\n"+
                                    "<soap12:Body>\r\n"+
                                        "<"+api+" xmlns=\"http://tempuri.org/\">\r\n";
            if (soapParams!=null)
            {
                foreach (System.Collections.Generic.KeyValuePair<string, string> soapParam in soapParams)
                {
                    soapBlob+="<"+soapParam.Key+">";
                    soapBlob+=soapParam.Value;
                    soapBlob+="</"+soapParam.Key+">\r\n";
                }
            }
            soapBlob+=                  "</"+api+">\r\n"+
                                    "</soap12:Body>\r\n"+
                                "</soap12:Envelope>\r\n";

            request.SetContentLengthAndBody(soapBlob);

            //
            request.Host=endpoint.ToString();
            request.Method="POST";
            return request;
        }

        internal static string ParseResponse(HttpClient.Response response, string api)
        {
            string openingTag="<"+api+"Result>";
            int start=response.ContentString.IndexOf(openingTag);
            if (start==-1)
            {
                throw new UnexpectedTestResultException("Unable to find start tag "+openingTag+" in response:\n"+response);
            }
            start+=openingTag.Length;

            string closingTag="</"+api+"Result>";
            int end=response.ContentString.IndexOf(closingTag);
            if (end==-1)
            {
                throw new UnexpectedTestResultException("Unable to find end tag "+closingTag+" in response:\n"+response);
            }

            return response.ContentString.Substring(start, end-start);
        }

        internal static HttpClient.Response SendReceive(HttpClient.Request request, System.Net.IPEndPoint endpoint)
        {
            HttpClient client=new HttpClient(endpoint);
            client.SendRequest(request);
            HttpClient.Response response=client.GetResponse();
            VerifyResponse(request, response);
            return response;
        }

        private static void VerifyResponse(HttpClient.Request request, HttpClient.Response response)
        {
            if (response==null)
            {
                throw new HttpRequestTimeoutException("Http request timed out.");
            }

            if (response.Status!=200)
            {
                throw new HttpRequestFailedException(response.Status, "Http request failed with: "+response.Status);
            }
        }
    };
};