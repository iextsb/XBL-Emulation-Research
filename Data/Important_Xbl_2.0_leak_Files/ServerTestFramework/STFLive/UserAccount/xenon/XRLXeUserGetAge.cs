using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Database;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeUserGetAgeRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong  UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong  MachinePuid;
        [XRLPayloadFld(IsTitleId = true)]
        public uint TitleId;

        public XRLXeUserGetAgeRequest()
        {
            MachinePuid = MachineEditor.CreateNew().Id;
            TitleId = 0x584107f6; //TEXASHOLDEM_TITLE_ID
        }
        
        protected override string GetServiceName()
        {
            return "/xuacs/XeUserGetAge.ashx";
        }

        public bool Execute(out XRLXeUserGetAgeResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeUserGetAgeResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeUserGetAgeResponse Response)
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
                    Response = new XRLXeUserGetAgeResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeUserGetAgeResponse : XRLPayload
    {
        public byte userAge;
    }
}
