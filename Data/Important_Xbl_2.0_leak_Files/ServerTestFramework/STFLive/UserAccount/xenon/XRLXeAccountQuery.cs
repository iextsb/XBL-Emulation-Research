using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeAccountQuery : XRLPayload
    {
        public uint RequestType;
        public ushort RequestBytesLength;
        [WireInfo(SizeParam="requestBytesLength")]
        public byte[] RequestBytes;
        
        protected override string GetServiceName()
        {
            return "/xuacs/XeAccountQuery.ashx";
        }

        public bool Execute(out XRLXeAccountQueryResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeAccountQueryResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeAccountQueryResponse Response)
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
                    Response = new XRLXeAccountQueryResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeAccountQueryResponse : XRLPayload
    {
        public ushort ResponseBytesLength;
        [WireInfo(SizeParam="ResponseBytesLength")]
        public byte[] ResponseBytes;
    }
}
