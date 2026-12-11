using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    /// <summary>
    /// Request class for Preview Merge subscription. Takes primary and secondary puid
    /// </summary>
    public class PreviewMergeSubscriptionRequest : XRLPayload
    {
        // The xuid of the primary family gold primary user
        [XRLPayloadFld(IsUPuid = true)]
        public ulong primaryUserPuid = 0;

        // The xuid of the secondary  gold  user whose subscription is being merged with Primary
        public ulong secondaryUserPuid = 0;

        // 0 if there's no owner passport token, 1 if there is.
        // a passport token is required if the secondary user is not a
        // dependent of the primary user.
        [WireInfo(Max = 1)]
        public ushort ownerPassportTokenLength;

        // The passport token of the secondary's owner
        [WireInfo(SizeParam = "ownerPassportTokenLength")]
        public PassportToken[] ownerPassportToken;

        protected override string GetServiceName()
        {
             return "/xuacs/PreviewMergeSubscription.ashx"; 
        }
        public bool Execute(out PreviewMergeSubscriptionResponse response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out response);
        }
        public bool Execute(IPEndPoint endPoint, out PreviewMergeSubscriptionResponse response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);


            byte[] httpHeader = GenerateHttpHeader(endPoint, reqStream);
            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();


            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    response = new PreviewMergeSubscriptionResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }

    }
    /// <summary>
    /// Response for PreviewMergeSubscription Request
    /// </summary>
    public class PreviewMergeSubscriptionResponse : XRLPayload
    {
        //Months transfered to Family gold subscription
        public uint monthsTransereferred;

        //Next charge data for family gold subscription
        public DateTime nextChargeDate;
    }
}
