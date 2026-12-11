using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class PassportToken : WireData
    {
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPuid;   // Passport session ticket.

        public static implicit operator byte[] (PassportToken value)
        {
            return value.signedPuid;
        }

        public static implicit operator PassportToken(byte[] value)
        {
            PassportToken t = new PassportToken();
            t.signedPuid = value;
            return t;
        }
    }
    
    public class XRLXeUpdateParentalControls : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong    UserPuid           =0;

        [WireInfo(ArraySize = 8 /*XOn.PRIVILEGE_DWORD_LENGTH*/)]
        public uint[] UserGrantPrivileges;

        [WireInfo(ArraySize = 8 /*XOn.PRIVILEGE_DWORD_LENGTH*/)]
        public uint[] UserRestrictPrivileges;

        [WireInfo(Min = 1, Max = 300/*XOn.XONLINE_MAX_PARENTAL_CONTROLS_SOURCE_LENGTH * XOn.UTF8_MULT*/ )]
        public ushort SourceLength = 0;

        [WireInfo(SizeParam = "SourceLength")]
        public string Source;

        [WireInfo(MinSchemaVersion = "6.3")]
        public ushort tokenLength = 0;

        [WireInfo(MinSchemaVersion = "6.3", SizeParam = "tokenLength")]
        public PassportToken[] Tokens;

        [WireInfo(MinSchemaVersion = "6.5")]
        public uint setProfilePermissionEntries = 0;

        [WireInfo(MinSchemaVersion = "6.5")]
        public uint clearProfilePermissionEntries = 0;

        protected override string GetServiceName()
        {
            return "/xuacs/XeUpdateParentalControls.ashx";
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
        }

        public override bool Execute(LiveServer sServer)
        {
            return Execute(sServer.EPDefault);
        }

        public override bool Execute(IPEndPoint endPoint)
        {
            MemoryStream reqStream = new MemoryStream(1024);
            WriteStream(reqStream);

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    uRet = true;
                }
            }

            return uRet;
        }
    }

}
