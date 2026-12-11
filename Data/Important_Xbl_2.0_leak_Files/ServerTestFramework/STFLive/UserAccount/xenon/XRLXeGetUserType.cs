using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGetUserType : XRLPayload
    {

        public enum UserTypeEnum : byte
        {
            Xbox1User           = 0,
            XboxComUser         = 1,
            XenonUser           = 2,
            Xbox1LinkedUser     = 3
        }


        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid = 0;
        public ushort GamertagLength = 0;
        [WireInfo(SizeParam="GamertagLength")]
        public string Gamertag;

        public XRLXeGetUserType()
        {
            this.MachinePuid = 0xfa00000012341234;
        }
        
        protected override string GetServiceName()
        {
            return "/xuacs/XeGetUserType.ashx";
        }

        public bool Execute(out XRLXeGetUserTypeResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetUserTypeResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetUserTypeResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeGetUserTypeResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeGetUserTypeResponse : XRLPayload
    {
        public byte UserType;
    }
}
