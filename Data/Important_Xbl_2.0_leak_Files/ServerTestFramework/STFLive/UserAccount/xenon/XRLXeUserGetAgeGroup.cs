using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Database;


namespace ServerTestFramework.LiveService.UserAccount
{

    public enum UserAgeGroupEnum : uint
    {
        Child = 0,
        Teen = 1,
        Adult = 2,
    }

    public class XRLXeUserGetAgeGroupRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong  UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong  MachinePuid;
        [XRLPayloadFld(IsTitleId = true)]
        public uint TitleId;

        public XRLXeUserGetAgeGroupRequest()
        {
            MachinePuid = MachineEditor.CreateNew().Id;
            TitleId = 0x584107f6; //TEXASHOLDEM_TITLE_ID
        }
        
        protected override string GetServiceName()
        {
            return "/xuacs/XeUserGetAgeGroup.ashx";
        }

        public bool Execute(out XRLXeUserGetAgeGroupResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeUserGetAgeGroupResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeUserGetAgeGroupResponse Response)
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
                    Response = new XRLXeUserGetAgeGroupResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeUserGetAgeGroupResponse : XRLPayload
    {
        public uint userAgeGroup;
    }
}
