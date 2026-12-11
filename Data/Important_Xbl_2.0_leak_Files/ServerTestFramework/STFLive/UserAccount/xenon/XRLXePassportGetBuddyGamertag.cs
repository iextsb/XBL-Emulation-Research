using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXePassportGetBuddyGamertag : XRLPayload
    {    
        public ulong userPuid;
        public ushort buddyPmnLength = 0;
        [WireInfo(SizeParam="buddyPmnLength")]
        public string buddyPmn;


        protected override string GetServiceName()
        {
            return "/xuacs/XePassportGetBuddyGamertag.ashx";
        }

        public bool Execute(out XRLXePassportGetBuddyGamertagResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXePassportGetBuddyGamertagResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXePassportGetBuddyGamertagResponse Response)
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
                    Response = new XRLXePassportGetBuddyGamertagResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXePassportGetBuddyGamertagResponse : XRLPayload
    {
        public ulong buddyPuid;

        public ushort buddyGamertagLength = 0;

        [WireInfo(SizeParam="buddyGamertagLength")]
        public string buddyGamertag;
    }
}
