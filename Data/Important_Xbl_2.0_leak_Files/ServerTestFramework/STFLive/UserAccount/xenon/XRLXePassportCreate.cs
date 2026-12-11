using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXePassportCreate : XRLPayload
    {
        public ushort PassportMemberNameLength = 0;
        [WireInfo(SizeParam="PassportMemberNameLength")]
        public string PassportMemberName;
        public ushort SecretQuestionLength = 0;
        [WireInfo(SizeParam="SecretQuestionLength")]
        public string SecretQuestion;
        public ushort EncryptedPasswordLength = 0;
        [WireInfo(SizeParam="EncryptedPasswordLength")]
        public byte[] EncryptedPassword;
        
        [WireInfo(MinSchemaVersion = "4.0")]
        public byte countryId = 0;

        [WireInfo(MinSchemaVersion = "4.0")]
        public DateTime birthdate = DateTime.FromFileTimeUtc(0);

        // Max = 1 specifies that the data is optional, no other way to declare that in wiredata
        [WireInfo(MinSchemaVersion = "7.1", Max = 1)]
        public ushort accountProofLength;

        [WireInfo(MinSchemaVersion = "7.1", SizeParam = "accountProofLength")]
        public ProofData[] accountProof;

        private bool m_useAlternateUrl = false;

        public bool UseAlternateUrl
        {
            set { m_useAlternateUrl = value; }
            get { return m_useAlternateUrl; }
        }
        
        protected override string GetServiceName()
        {
            return "/xuacs/XePassportCreate.ashx";
        }

        public bool Execute(out XRLXePassportCreateResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXePassportCreateResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXePassportCreateResponse Response)
        {
            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );
            
            string[] additionalHeaderItems = null;
            if (m_useAlternateUrl)
            {
                IPAddress[] a = Dns.GetHostEntry(Dns.GetHostName()).AddressList;
                for (int i=0; i<a.Length; i++)
                {
                    if (a[i].ToString().IndexOf("10.20.2") == 0)
                    {
                        additionalHeaderItems = new string[1];
                        additionalHeaderItems[0] = "AlternatePassportUrl: http://" + a[i].ToString() + "/";
                    }
                }
            }

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXePassportCreateResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXePassportCreateResponse : XRLPayload
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SessionToken;
    }
}