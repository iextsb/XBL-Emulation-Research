using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Utilities;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeCreateXboxComAccount : XRLPayload
    {
        public ushort FirstNameLength = 0;
        [WireInfo(SizeParam="FirstNameLength")]
        public string FirstName = "John";
        public ushort LastNameLength = 0;
        [WireInfo(SizeParam="LastNameLength")]
        public string LastName = "Smith";
        public ushort GamertagLength = 0;
        [WireInfo(SizeParam="GamertagLength")]
        public string Gamertag = "";
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid = 0xffed000022224444;  // xbox.com creates accounts starting/ with 0xFFED
        public ulong UserPassportPuid = 0;
        public ulong OwnerPassportPuid = 0;
        public DateTime Birthdate = DateTime.UtcNow.AddYears(-25);
        public ushort EmailLength;
        [WireInfo(SizeParam="EmailLength")]
        public string Email = "john.smith" + Global.PassportMemberDomain;
        public ushort LanguageId = 1;
        public byte CountryId = 103;
        public byte ParentalControlGroupId = 0;
        public byte MsftOptIn = 0;
        public byte PartnerOptIn = 0;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public byte PaymentInstrumentType = 0;
        public CreditCardInfoData CreditCardInfo;
        public DirectDebitInfoData DirectDebitInfo;

        
        private Random m_rnd;

        public XRLXeCreateXboxComAccount() : this((byte)XeUser.Country.US, (ushort)XeUser.Language.en)
        {
        }

        public XRLXeCreateXboxComAccount(byte countryId, ushort languageId)
        {
            this.CountryId = countryId;
            this.LanguageId = languageId;
            m_rnd = new Random((int)DateTime.Now.Ticks);
            RandomEx rnd = new RandomEx();
            this.Gamertag = rnd.GenerateRandomString("XEN", 15);

            this.AddressInfo = new AddressInfoData();
            this.AddressInfo.SetDefaultAddress((XeUser.Country)countryId);

            this.PhoneInfo = new PhoneInfoData();
            this.PhoneInfo.PhonePrefix = "425";
            this.PhoneInfo.PhoneNumber = "707-5555";

            this.CreditCardInfo = new CreditCardInfoData();
            this.DirectDebitInfo = new DirectDebitInfoData();

            // need to use HTTP auth for web-only requests
            UseHttpAuth = true;

            this.Slot.titleId = XOn.WEB_TITLE_ID;
        }


        protected override string GetServiceName()
        {
            return "/xuacs/XeCreateXboxComAccount.ashx";
        }

        public bool Execute(out XRLXeCreateXboxComAccountResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeCreateXboxComAccountResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeCreateXboxComAccountResponse Response)
        {
            // Removed the following line because bug #48041 caused dummpy passport puids to fail user account creation
            //ulong dummyPassportPuid = (((ulong)m_rnd.Next()) << 32) + ((ulong)m_rnd.Next());
            if (this.UserPassportPuid == 0)
            {
                UacsCommon UACS = new UacsCommon();
                UacsCommon.PassportUser ppu = UACS.CreatePassportUser(CountryId);
                this.UserPassportPuid = ppu.PassportPuid;
            }

            if (this.OwnerPassportPuid == 0) this.OwnerPassportPuid = this.UserPassportPuid;

            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeCreateXboxComAccountResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeCreateXboxComAccountResponse : XRLPayload
    {
        public ulong UserPuid = 0;
    }
}