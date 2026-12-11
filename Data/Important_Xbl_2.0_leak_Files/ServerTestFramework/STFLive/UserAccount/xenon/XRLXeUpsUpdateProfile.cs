using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeUpsUpdateProfile : XRLPayload
    {
        public ushort ProfileLength = 0;
        [WireInfo(SizeParam="ProfileLength")]        
        public string Profile;

        public XRLXeUpsUpdateProfile()
        {
            Slot.titleId = XOn.WEB_TITLE_ID;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeUpsUpdateProfile.ashx";
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
        }

        public override bool Execute(LiveServer sServer)
        {
            return Execute(sServer.EPDefault);
        }

        public override bool Execute(IPEndPoint endPoint)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    uRet = true;
                }
            }

            return uRet;
        }
    }
}
