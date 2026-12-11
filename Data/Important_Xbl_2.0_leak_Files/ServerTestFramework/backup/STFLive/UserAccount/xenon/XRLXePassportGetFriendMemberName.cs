using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXePassportGetFriendMemberName : XRLPayload
    {    
        public ulong userPuid;
        public ulong friendPuid;

        protected override string GetServiceName()
        {
            return "/xuacs/XePassportGetFriendMemberName.ashx";
        }

        public bool Execute(out XRLXePassportGetFriendMemberNameResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXePassportGetFriendMemberNameResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXePassportGetFriendMemberNameResponse Response)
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
                    Response = new XRLXePassportGetFriendMemberNameResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXePassportGetFriendMemberNameResponse : XRLPayload
    {
        public ushort friendPmnLength = 0;
        [WireInfo(SizeParam="friendPmnLength")]
        public string friendPmn;
    }
}
