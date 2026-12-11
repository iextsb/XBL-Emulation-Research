using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeEnumFamilyMembersRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong requestorPuid;

        [WireInfo(MinSchemaVersion = "7.0", Max = 1)]
        public ushort userPassportTokenLength = 0;

        [WireInfo(MinSchemaVersion = "7.0", SizeParam = "userPassportTokenLength")]
        public PassportToken[] userPassportToken = null;

        public XRLXeEnumFamilyMembersRequest()
        {
            // Set up a default schema version
            this.SchemaVersion = WireData.MakeSchemaVersion(6, 9);
        }

        protected override string GetServiceName()
        {
            return "/xuacs/EnumFamilyMembers.ashx";
        }

        public bool Execute(out XRLXeEnumFamilyMembersResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeEnumFamilyMembersResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeEnumFamilyMembersResponse Response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            Console.WriteLine("Execute Called...");

            byte[] httpHeader = GenerateHttpHeader(endPoint, reqStream);
            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();

            Console.WriteLine("HTTP Header: {0}", new string(AE.GetChars(httpHeader)));

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Console.WriteLine("Internal Execute Returned {0}", bRet);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLXeEnumFamilyMembersResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class FamilyDefs
    {
        public const ushort FAMILY_OWNER = 0x0001;
        public const ushort FAMILY_SUBSCRIPTION_GOLD = 0x0002;
    }

    public class FamilyMember : WireData
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong userPuid;

        public ushort userFlags = 0; // FAMILY_* flags from FamilyDefs

        [WireInfo(ArraySize = 16)] // XONLINE_GAMERTAG_SIZE
        public string gamertag;

		public FamilyMember()
		{
		}
		
		public FamilyMember(XeUser user, ushort UserFlags)
		{
			userPuid = user.UserPuid;
			userFlags = UserFlags;
			gamertag = user.Gamertag;
		}
    }

    public class XRLXeEnumFamilyMembersResponse : XRLPayload
    {
        // 25 dependents + owner
        public const int MAX_FAMILY_MEMBERS = 26;

        [WireInfo(Max = MAX_FAMILY_MEMBERS)]
        public ushort numFamilyMembers = 0;

        [WireInfo(SizeParam = "numFamilyMembers")]
        public FamilyMember[] familyMembers;               
    }
}
