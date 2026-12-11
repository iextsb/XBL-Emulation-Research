using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.protocol;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGetPassportCredentialListByName : XRLPayload
    {    
        public ushort memberNameLength;

        [WireInfo(SizeParam = "memberNameLength")]
        public string memberName;

        protected override string GetServiceName()
        {            
            return "/xuacs/XeGetPassportCredentialListByName.ashx";
        }

        public bool Execute(out XRLXeGetPassportCredentialListByNameResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetPassportCredentialListByNameResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetPassportCredentialListByNameResponse Response)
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
                    Response = new XRLXeGetPassportCredentialListByNameResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class PassportCredentialInfoData : WireData
    {
        [WireInfo(HexString = true)]
        public ulong PassportPuid;

        public ushort PassportMemberNameLength = 0;

        [WireInfo(SizeParam = "PassportMemberNameLength")]
        public string PassportMemberName;

        public bool IsActive;
    }
        
    public class XRLXeGetPassportCredentialListByNameResponse : XRLPayload
    {
        public ushort passportCredentialCount;
    
        [WireInfo(SizeParam="passportCredentialCount")]
        public PassportCredentialInfoData [] credentials;         
    }
}
