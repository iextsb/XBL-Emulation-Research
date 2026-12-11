using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXePassportLogin : XRLPayload
    {
        public ushort PassportMemberNameLength = 0;
        [WireInfo(SizeParam="PassportMemberNameLength")]
        public string PassportMemberName;
        public ushort EncryptedSessionKeyLength = 0;
        [WireInfo(SizeParam="EncryptedSessionKeyLength")]
        public byte[] EncryptedSessionKey;
        public ushort EncryptedPasswordLength = 0;
        [WireInfo(SizeParam="EncryptedPasswordLength")]
        public byte[] EncryptedPassword;
        public ushort EncryptedTokenRequestLength = 0;
        [WireInfo(SizeParam="EncryptedTokenRequestLength")]
        public byte[] EncryptedTokenRequest;
        [WireInfo(MinSchemaVersion="3.0")]
        public int EPLServiceId = XOn.XONLINE_PASSPORT_LOGIN_XBOXLIVE_SERVICE_ID;

        [WireInfo(Serialize=false)]
        public uint overrideRequestSchemaVersion = 0;
        [WireInfo(Serialize=false)]
        public uint overrideResponseSchemaVersion = 0;
        
        private bool m_useEmulator = false;
        private string m_alternateUrl = "";
        public bool UseEmulator { get { return m_useEmulator; } set { m_useEmulator = value; } }
        public string AlternateUrl { get { return m_alternateUrl; } set { m_alternateUrl = value;  } }
        
        protected override string GetServiceName()
        {
            return "/xuacs/XePassportLogin.ashx";
        }

        public bool Execute(out XRLXePassportLoginResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXePassportLoginResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXePassportLoginResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            if (m_useEmulator)
            {
                base.CustomHeader = "AlternatePassportUrl:  " + m_alternateUrl + "\r\n"; 
            }

            // Special case for testing legacy XePassportLogin
            if(this.overrideRequestSchemaVersion != 0)
                this.SchemaVersion = this.overrideRequestSchemaVersion;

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
                    Response = new XRLXePassportLoginResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    // Special case for testing legacy XePassportLogin
                    if(this.overrideResponseSchemaVersion != 0)
                        Response.SchemaVersion = this.overrideResponseSchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXePassportLoginResponse : XRLPayload
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SessionToken;
        [WireInfo(MinSchemaVersion="3.0")]
        public ushort nonceLength;
        [WireInfo(SizeParam="nonceLength", MinSchemaVersion="3.0")]
        public byte[] nonce;
        [WireInfo(MinSchemaVersion="3.0")]
        public ushort cipherValueLength;
        [WireInfo(SizeParam="cipherValueLength", MinSchemaVersion="3.0")]
        public byte[] cipherValue;
    }
}
