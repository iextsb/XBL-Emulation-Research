using ServerTestFramework;
using ServerTestFramework.Utilities;

using xonline.common.config;

namespace ServerTestFramework.LiveService.TestFdXsts
{
    //All methods of TestFdXstsClientBase should fail with one of these two exceptions only
    public class HttpRequestFailedException: System.Exception
    {
        public int HttpError;

        public HttpRequestFailedException(int code, string message): base(message)
        {
            HttpError=code;
        }
    };

    public class HttpRequestTimeoutException: System.Exception
    {
        public HttpRequestTimeoutException(string message): base(message)
        {
        }
    };

    public abstract class TestFdXstsClientBase
    {
        public System.Collections.Generic.List<string> AdditionalHeaders=new System.Collections.Generic.List<string>();
        public System.Net.IPEndPoint EndPoint=null;
        public int ExpectedHttpResponseCode=200; //success

        public void AddClaimToken(string token)
        {
            AdditionalHeaders.Add("Authorization: XBL2.0 x="+token);
        }

        public HttpClient GenerateHttpClient()
        {
            return new HttpClient(EndPoint);
        }

        internal delegate void VoidFunction();
        //Derived classes call this with the delegate that does the real work.  This will catch HttpRequestFailedException to enforce ExpectedHttpResponseCode.
        internal void ExecuteAndHandleHttpResponse(VoidFunction vfunc)
        {
            try
            {
                vfunc();

                if (ExpectedHttpResponseCode!=200)
                {
                    throw new UnexpectedTestResultException("Expected HTTP response code "+ExpectedHttpResponseCode+" but got 200");
                }
            }
            catch (HttpRequestFailedException hrfe)
            {
                if (ExpectedHttpResponseCode==200)
                {
                    throw;
                }
                else if (ExpectedHttpResponseCode!=hrfe.HttpError)
                {
                    throw new UnexpectedTestResultException("Expected HTTP response code "+ExpectedHttpResponseCode+" but got "+hrfe.HttpError, hrfe);
                }
            }
        }
    };

    public enum ProtocolToUse
    {
        Soap,
        Wcf,
        Mvc
    }
};