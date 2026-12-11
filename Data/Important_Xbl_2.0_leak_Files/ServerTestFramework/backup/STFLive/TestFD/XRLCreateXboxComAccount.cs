using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.UserAccount;


namespace ServerTestFramework.LiveService.TestFD
{
    public class XRLCreateXboxComAccount : XRLPayload
    {
        public int accessRequested;

        public ushort FirstNameLength = 0;
        [WireInfo(SizeParam = "FirstNameLength")]
        public string firstName;

        public ushort LastNameLength = 0;
        [WireInfo(SizeParam = "LastNameLength")]
        public string lastName;

        public ushort GamertagLength = 0;
        [WireInfo(SizeParam = "GamertagLength")]
        public string gamertag;

        public ushort EmailLength;
        [WireInfo(SizeParam = "EmailLength")]
        public string email;

        public DateTime birthdate;

        [WireInfo(HexString = true)]
        public ulong userPassportPuid = 0;

        [WireInfo(HexString = true)]
        public ulong ownerPassportPuid = 0;

        public byte msftOptIn;

        public byte partnerOptIn;

        public byte parentalControlGroupId = 0;

        [WireInfo(Min = 1, Max = XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public XRLCreateXboxComAccount()
        {
        }


        protected override string GetServiceName()
        {
            return "/testfd/CreateXboxComAccount.ashx";
        }

        public bool Execute(out XRLCreateXboxComAccountResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLCreateXboxComAccountResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLCreateXboxComAccountResponse Response)
        {
            // Removed the following line because bug #48041 caused dummpy passport puids to fail user account creation
            //ulong dummyPassportPuid = (((ulong)m_rnd.Next()) << 32) + ((ulong)m_rnd.Next());
            if (this.userPassportPuid == 0)
            {
                UacsCommon UACS = new UacsCommon();
                UacsCommon.PassportUser ppu = UACS.CreatePassportUser(countryId);
                this.userPassportPuid = ppu.PassportPuid;
            }

            if (this.ownerPassportPuid == 0) this.ownerPassportPuid = this.userPassportPuid;

            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLCreateXboxComAccountResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLCreateXboxComAccountResponse : XRLPayload
    {
        public ulong UserPuid = 0;
    }
}