using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLArgoAuthenticateAccount: XRLPayload 
    {
        public ushort PassportTicketLength;
        [WireInfo(SizeParam="PassportTicketLength")]
        public string PassportTicket;

        public XRLArgoAuthenticateAccount() : base() 
        {
            UseHttpAuth = true;
            Slot.titleId = XOn.CRUX_TITLE_ID;
            
        }
        
        
        protected override string GetServiceName() 
        {
            return "/xuacs/ArgoAuthenticateAccount.ashx";
        }
        
        public bool Execute(out XRLArgoAuthenticateAccountResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLArgoAuthenticateAccountResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLArgoAuthenticateAccountResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLArgoAuthenticateAccountResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLArgoAuthenticateAccountResponse: XRLPayload 
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        public ulong OfferId;
        public int SubscriptionStatusId;
        public DateTime PurchaseDate;
        public DateTime EndDate;
        public byte HasViolations;
        public ulong renewalOfferId;
    }
    
}
