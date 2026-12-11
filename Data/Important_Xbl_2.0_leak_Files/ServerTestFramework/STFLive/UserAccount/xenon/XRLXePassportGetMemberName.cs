using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXePassportGetMemberName : XRLPayload
    {    
        public ulong userPuid;

        protected override string GetServiceName()
        {
            return "/xuacs/XePassportGetMemberName.ashx";
        }

        public bool Execute(out XRLXePassportGetMemberNameResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXePassportGetMemberNameResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXePassportGetMemberNameResponse Response)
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
                    Response = new XRLXePassportGetMemberNameResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXePassportGetMemberNameResponse : XRLPayload
    {
        public ushort UserPmnLength = 0;        
        [WireInfo(SizeParam="UserPmnLength")]
        public string UserPmn;
        
        public ushort ParentPmnLength = 0;        
        [WireInfo(SizeParam="ParentPmnLength")]
        public string ParentPmn;

        [WireInfo(MinSchemaVersion = "3.1")]
        public ushort cidLength = 0;

        [WireInfo(SizeParam = "cidLength", MinSchemaVersion = "3.1")]
        public string userCid;
    }
}
