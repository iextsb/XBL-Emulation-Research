using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGetPointsBalance : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong userPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong machinePuid;

        
        protected override string GetServiceName()
        {
            return "/xuacs/XeGetPointsBalance.ashx";
        }

        public bool Execute(out XRLXeGetPointsBalanceResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetPointsBalanceResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetPointsBalanceResponse Response)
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
                    Response = new XRLXeGetPointsBalanceResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeGetPointsBalanceResponse : XRLPayload
    {
        public uint PointsBalance;
        public byte DmpAccountStatus;
        public byte ResponseFlags;
    }
}
