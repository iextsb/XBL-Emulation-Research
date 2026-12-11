using System;
using System.Net;
using System.IO;
using xonline.common.config;



namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLGetNoAgeOut : XRLPayload
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPassportPuid;

        protected override string GetServiceName()
        {
            return "/xuacs/GetNoAgeOut.ashx";
        }

        public bool Execute(out XRLGetNoAgeOutResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLGetNoAgeOutResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLGetNoAgeOutResponse Response)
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
                    Response = new XRLGetNoAgeOutResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLGetNoAgeOutResponse : XRLPayload
    {
        public bool  noAgeOut;
    }
}