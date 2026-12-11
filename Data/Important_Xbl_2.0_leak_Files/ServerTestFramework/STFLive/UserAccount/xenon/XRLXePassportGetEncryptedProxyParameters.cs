using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXePassportGetEncryptedProxyParameters : XRLPayload
    {
        [WireInfo(MinSchemaVersion="3.0")]
        public int EPLServiceId = 0;

        protected override string GetServiceName()
        {
            return "/xuacs/XePassportGetEncryptedProxyParameters.ashx";
        }

        public bool Execute(out XRLXePassportGetEncryptedProxyParametersResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXePassportGetEncryptedProxyParametersResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXePassportGetEncryptedProxyParametersResponse Response)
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
                    Response = new XRLXePassportGetEncryptedProxyParametersResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXePassportGetEncryptedProxyParametersResponse : XRLPayload
    {
        public ushort LoginTokenRequestLength = 0;
        [WireInfo(SizeParam="LoginTokenRequestLength")]
        public string LoginTokenRequest;
        public uint PublicKeyPublicExponent;
        public ushort PublicKeyModulusLength;
        [WireInfo(SizeParam="PublicKeyModulusLength")]
        public byte[] PublicKeyModulus;
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_PUBLIC_KEY_DIGEST_LEN)]
        public byte[] PublicKeyDigest;
    }
}
