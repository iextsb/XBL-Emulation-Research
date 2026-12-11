using System;
using System.Net;


namespace ServerTestFramework.LiveService.Billing.WebBilling
{
    /// <summary>
    /// This class will be used to post the webrequest to corresponding interface
    /// </summary>
    public class PostRequest
    {
        public static bool UseFakeAA = true;
	    public PostRequest()
	    {

	    }

        public static uint SendRequest(ulong passportPuid, IPEndPoint endPoint, WebHeaderCollection headers, WebRequestBase request, WebResponseBase response)
        {
            System.Net.WebClient wbclient = new System.Net.WebClient();
            string xErr;
            byte[] respData;
            uint hr = 0;

            //convert the request to an array of bytes.
            byte[] sendData = (byte[])request;

            //build the url         
            string url = "http://" + endPoint.Address.ToString() + ":" + endPoint.Port.ToString() + request.GetRelativeUrl();
            Global.RO.Info("URL: " + url);

            if (headers == null)
            {
                headers = new System.Net.WebHeaderCollection();
            }

            ServerTestFramework.LiveService.FakeAAInfoNameSpace.FakeAAInfo  fAAInfo = new ServerTestFramework.LiveService.FakeAAInfoNameSpace.FakeAAInfo (passportPuid);
            //Add the FakeAAInfo to the request header
            headers.Add(xonline.common.service.XHttpHdr.AUTHZ, fAAInfo.ConvertToHttpHeaderValue());
            wbclient.Headers.Add(headers);
            wbclient.Headers.Add("User-Agent", "Mozilla/4.0 (compatible; MSIE 7.0; Windows NT 5.1)");
            try
            {
                respData = wbclient.UploadData(url, request.GetHttpMethod(), sendData);
                xErr = wbclient.ResponseHeaders["X-Err"];
                if (xErr != null)
                {
                    if (xErr.StartsWith("0x") || xErr.StartsWith("0X")) xErr = xErr.Substring(2);
                    hr = Convert.ToUInt32(xErr, 16);
                }
            }
            catch (System.Net.WebException e)
            {
                HttpWebResponse httpResp = (HttpWebResponse)e.Response;
                HttpStatusCode status = HttpStatusCode.BadRequest;
                string respDesc = "SendRequest failed. But no response data is available.";
                if (httpResp != null)
                {
                    status = httpResp.StatusCode;
                    respDesc = httpResp.StatusDescription;

                    // get the X-Err header from response
                    xErr = httpResp.Headers["X-Err"];
                    if (xErr != null)
                    {
                        if (xErr.StartsWith("0x") || xErr.StartsWith("0X")) xErr = xErr.Substring(2);
                        hr = Convert.ToUInt32(xErr, 16);
                    }

                    if (httpResp.ContentLength > 0)
                    {
                        long contentLen = httpResp.ContentLength;
                        System.IO.Stream stream1 = httpResp.GetResponseStream();
                        System.Text.Encoding encode = System.Text.Encoding.GetEncoding("utf-8");
                        // Pipes the stream to a higher level stream reader with the required encoding format. 
                        System.IO.StreamReader readStream = new System.IO.StreamReader(stream1, encode);
                        char[] read = new char[contentLen];
                        int count = readStream.Read(read, 0, read.Length);
                        //respData = Encoding.UTF8.GetString(read);
                        String str = new String(read, 0, count);
                        respDesc = str;
                    }
                }

                throw new ServerTestFramework.XErrException(hr, url + status + e.Message, e);
            }
            if (response != null && respData != null && respData.Length != 0)
            {
                System.IO.BinaryReader reader = new System.IO.BinaryReader(new System.IO.MemoryStream(respData));
                response.ReadFromRequest(reader, (System.Text.UTF8Encoding)System.Text.Encoding.UTF8, respData.Length, null);
            }
            return hr;
        }
    }
}