using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLGetUserTenure : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsTitleId = true)]
        public uint TitleId;
        
        public XRLGetUserTenure()
        {
            this.TitleId = XOn.XENON_DASH_TITLE_ID;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/GetUserTenure.ashx";
        }

        public bool Execute(out XRLGetUserTenureResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLGetUserTenureResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLGetUserTenureResponse Response)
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
                    Response = new XRLGetUserTenureResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLGetUserTenureResponse : XRLPayload
    {
        public int TenureLevel;
        public int TenureMilestone;
        public DateTime NextMilestoneDate;
    }
}
