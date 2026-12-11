//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

using System;
using System.IO;
using System.Net;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeVerifyParentCreditCardEx : XRLPayload
    {
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid = 0;
        [XRLPayloadFld(IsTitleId=true)]    
        public uint TitleId = 0;
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedParentPassportPuid;
        public ushort ParentPassportMemberNameLength = 0;
        [WireInfo(SizeParam="ParentPassportMemberNameLength")]
        public string ParentPassportMemberName;
        public ushort LanguageId;
        public byte CountryId;
        public ushort FirstNameLength = 0;
        [WireInfo(SizeParam="FirstNameLength")]
        public string FirstName = "";
        public ushort LastNameLength = 0;
        [WireInfo(SizeParam="LastNameLength")]
        public string LastName = "";
        public ushort EmailLength;
        [WireInfo(SizeParam="EmailLength")]
        public string Email;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public CreditCardInfoDataEx CreditCardInfoEx;
        private ulong m_passportPuid;
        public ulong PassportPuid { get { return m_passportPuid; } }

        public XRLXeVerifyParentCreditCardEx()
        {
			this.Slot.SetClientType(FakeSG.CSGInfo.ClientType.Xenon);

			// populate with dummy data

            this.MachinePuid = 0xfa00000012341234;
            this.TitleId = XOn.XENON_DASH_TITLE_ID;

            this.LanguageId = 1;
            this.CountryId = 103;

            this.FirstName = "MrDad";
            this.LastName = "OfMinor";
            this.Email = "MrDad.OfMinor" + Global.PassportMemberDomain;

            m_passportPuid = Utilities.PassportUtilities.GenerateRandomULong();
            this.SignedParentPassportPuid = Utilities.PassportUtilities.GenerateSessionToken(m_passportPuid, Slot.Key);
            this.ParentPassportMemberName = "xbltest-" + Guid.NewGuid().ToString() + Global.PassportMemberDomain;

            this.AddressInfo = new AddressInfoData();
            this.PhoneInfo = new PhoneInfoData();
            this.CreditCardInfoEx = new CreditCardInfoDataEx();

            this.AddressInfo.Street1 = "4455 148th Ave NE";
            this.AddressInfo.Street2 = "";
            this.AddressInfo.City = "Bellevue";
            this.AddressInfo.District = "";
            this.AddressInfo.State = "WA";
            this.AddressInfo.PostalCode = "98007";

            this.PhoneInfo.PhonePrefix = "425";
            this.PhoneInfo.PhoneNumber = "861-6245";
            this.PhoneInfo.PhoneExtension = "";
        
            string ccn = ServerTestFramework.Utilities.CreditCardRandomizer.GetRandomAccountNumber("visa");
            this.CreditCardInfoEx.AccountHolderName = "MrDad OfMinor";
            this.CreditCardInfoEx.EncryptedAccountNumber = ccn;
            this.CreditCardInfoEx.CardType = (byte)CreditCardInfoData.CreditCardType.Visa;
            this.CreditCardInfoEx.EncryptedCcvNumber = "123";
            this.CreditCardInfoEx.ExpirationDate = DateTime.UtcNow.AddYears(2);
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeVerifyParentCreditCardEx.ashx";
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
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    uRet = true;
                }
            }

            return uRet;
        }
    }
}
