namespace ServerTestFramework.LiveService.TestFdXsts.Wcf
{
    public class WcfCommon
    {
        internal static void VerifyResponse(System.Net.HttpWebResponse response)
        {
            if ((int)response.StatusCode!=200)
            {
                throw new ServerTestFramework.LiveService.TestFdXsts.HttpRequestFailedException((int)response.StatusCode, "Got HTTP Response code: "+(int)response.StatusCode);
            }
        }
    };
}