using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeReserveGamertag : XRLPayload
    {
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid = 0xfa00000032323232;
        public byte CountryId = 103;
        public ushort MaxSuggestedNames = 10;
        public ushort GamertagLength  = 0;
        [WireInfo(SizeParam="GamertagLength")]
        public string Gamertag;
            
        protected override string GetServiceName()
        {
            return "/xuacs/XeReserveGamertag.ashx";
        }

        public bool Execute(out XRLXeReserveGamertagResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeReserveGamertagResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeReserveGamertagResponse Response)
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
                    Response = new XRLXeReserveGamertagResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeReserveGamertagSuggestedName : XRLPayload
    {
        public ushort NameLength;
        [WireInfo(SizeParam="NameLength")]
        public string Name;
    }

    public class XRLXeReserveGamertagResponse : XRLPayload
    {
        public uint hr;
        public ushort NameCount;
        [WireInfo(SizeParam="NameCount")]
        public XRLXeReserveGamertagSuggestedName[] names;
    }

}
