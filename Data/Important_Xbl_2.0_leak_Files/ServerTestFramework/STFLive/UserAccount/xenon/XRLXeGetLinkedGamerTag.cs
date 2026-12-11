using System;
using System.Net;
using System.IO;
using xonline.common.config;



namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGetLinkedGamertag : XRLPayload
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPassportPuid;

        protected override string GetServiceName()
        {
            return "/xuacs/XeGetLinkedGamertag.ashx";
        }

        public bool Execute(out XRLXeGetLinkedGamertagResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetLinkedGamertagResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetLinkedGamertagResponse Response)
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
                    Response = new XRLXeGetLinkedGamertagResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeGetLinkedGamertagResponse : XRLPayload
    {
        [WireInfo(HexString = true)]
        public ulong UserPuid;

        [WireInfo(Min = 1, Max = XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort GamertagLength = 0;

        [WireInfo(SizeParam = "GamertagLength")]
        public string Gamertag;
    }
}