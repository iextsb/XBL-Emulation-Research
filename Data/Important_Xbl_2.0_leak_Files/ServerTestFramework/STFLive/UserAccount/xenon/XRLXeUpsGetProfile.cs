using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeUpsGetProfile : XRLPayload
    {
        public ulong  Puid;
        public ushort AttributesLength = 0;
        [WireInfo(SizeParam="AttributesLength")]
        public string Attributes;

        public XRLXeUpsGetProfile()
        {
            this.Slot.titleId = XOn.WEB_TITLE_ID;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeUpsGetProfile.ashx";
        }

        public bool Execute(out XRLXeUpsGetProfileResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeUpsGetProfileResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeUpsGetProfileResponse Response)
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
                    Response = new XRLXeUpsGetProfileResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeUpsGetProfileResponse : XRLPayload
    {
        public ushort ProfileLength = 0;
        [WireInfo(SizeParam="ProfileLength")]        
        public string Profile;
    }
}
