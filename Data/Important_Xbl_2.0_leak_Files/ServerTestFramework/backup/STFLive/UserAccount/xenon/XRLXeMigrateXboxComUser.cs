using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.LiveService.Billing;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeMigrateXboxComUser : XRLPayload
    {
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedPassportPuid;
        public ulong OfflineXuid;
        [XRLPayloadFld(IsTitleId = true)]
        public uint TitleId;
        [XRLPayloadFld(IsMPuid = true)]
        public ulong MachinePuid;
        public byte CountryId;
        public ushort LanguageId;
        public ulong OfferId = 0;
        public ushort BillingTokenLength = 0;
        [WireInfo(SizeParam = "BillingTokenLength")]
        public string BillingToken = "";
        public ushort FirstNameLength = 0;
        [WireInfo(SizeParam = "FirstNameLength")]
        public string FirstName;
        public ushort LastNameLength = 0;
        [WireInfo(SizeParam = "LastNameLength")]
        public string LastName;
        public ushort EmailLength;
        [WireInfo(SizeParam = "EmailLength")]
        public string Email;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public byte PaymentInstrumentType = 0;
        public CreditCardInfoData CreditCardInfo;
        public DirectDebitInfoData DirectDebitInfo;

        public XRLXeMigrateXboxComUser()
            : this((byte)XeUser.Country.US, (ushort)XeUser.Language.en)
        {
        }

        public XRLXeMigrateXboxComUser(byte countryId, ushort languageId)
        {
            Slot.SetClientType(FakeSG.CSGInfo.ClientType.Xenon);
            TitleId = XOn.XENON_DASH_TITLE_ID;
            MachinePuid = 0xfa00000012341234;
            CountryId = countryId;
            LanguageId = languageId;
            OfferId = Offers.GetBaseOfferId(Offers.BaseOffers.SilverFreeTrial);
            PaymentInstrumentType = (byte)XRLXeAddPaymentInstrument.PaymentInstrumentTypeEnum.None;
            FirstName = "Clippy";
            LastName = "Paperclip";
            Email = "annoyingfeature@microsoft.com";
            AddressInfo = new AddressInfoData();
            AddressInfo.SetDefaultAddress((XeUser.Country)CountryId);
            PhoneInfo = new PhoneInfoData();
            PhoneInfo.PhonePrefix = "425";
            PhoneInfo.PhoneNumber = "707-5555";
            CreditCardInfo = new CreditCardInfoData();
            DirectDebitInfo = new DirectDebitInfoData();
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeMigrateXboxComUser.ashx";
        }

        public bool Execute(out XRLXeMigrateXboxComUserResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeMigrateXboxComUserResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeMigrateXboxComUserResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeMigrateXboxComUserResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeMigrateXboxComUserResponse : XRLPayload
    {
		public ulong UserPuid;
		
        [WireInfo(ArraySize=(int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] XenonKey;

		public ushort GamerTagLength;
		[WireInfo(SizeParam="GamerTagLength")]
		public string GamerTag;

        public ushort DomainLength;
        [WireInfo(SizeParam="DomainLength")]
        public string Domain;

        public ushort RealmLength;
        [WireInfo(SizeParam="RealmLength")]
        public string Realm;

        public int ParentalControlGroupId;

        public int CultureId;
		
    }
}
