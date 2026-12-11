//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

using System;
using System.IO;
using System.Net;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeCreateLiveAccountEx : XRLPayload
    {
        private Random m_rnd;
        private ulong m_dummyPuid;
        public ulong DummyPuid { get { return m_dummyPuid; } }

        public XRLXeCreateLiveAccountEx()
        {
            m_rnd = new Random((int)DateTime.Now.Ticks);
            Slot.SetClientType(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.Xenon);
        }

        [XRLPayloadFld(IsMPuid = true)]
        public ulong MachinePuid = MachineEditor.CreateNew().Id;  // xenon machines must start with 0xfa00
        public ulong offlineXuid = 0;
        [XRLPayloadFld(IsTitleId = true)]
        public uint TitleId = 0;
        public ushort FirstNameLength = 0;
        [WireInfo(SizeParam = "FirstNameLength")]
        public string FirstName = "";
        public ushort LastNameLength = 0;
        [WireInfo(SizeParam = "LastNameLength")]
        public string LastName = "";
        public ushort GamertagLength = 0;
        [WireInfo(SizeParam = "GamertagLength")]
        public string Gamertag = "";
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedUserPassportPuid;
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedOwnerPassportPuid;
        public ulong OfferId = 0;
        public ushort BillingTokenLength = 0;
        [WireInfo(SizeParam = "BillingTokenLength")]
        public string BillingToken = "";
        public DateTime Birthdate;
        public ushort EmailLength;
        [WireInfo(SizeParam = "EmailLength")]
        public string Email;
        public ushort LanguageId;
        public byte CountryId;
        public int ParentalControlGroupId = 0;
        public byte MsftOptIn;
        public byte PartnerOptIn;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public byte PaymentInstrumentType = 0;
        public CreditCardInfoDataEx CreditCardInfo;
        public DirectDebitInfoDataEx DirectDebitInfo;
        public ushort ReservedBytesLength = 0;
        [WireInfo(SizeParam = "ReservedBytesLength")]
        public byte[] ReservedBytes;


        protected override string GetServiceName()
        {
            return "/xuacs/XeCreateLiveAccountEx.ashx";
        }

        public bool Execute(out XRLXeCreateLiveAccountResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeCreateLiveAccountResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeCreateLiveAccountResponse Response)
        {
            // Removed the following line because bug #48041 caused dummpy passport puids to fail user account creation
            // m_dummyPuid = (((ulong)m_rnd.Next()) << 32) + ((ulong)m_rnd.Next());
            if (this.SignedUserPassportPuid == null)
            {
                UacsCommon UACS = new UacsCommon();
                UacsCommon.PassportUser ppu = UACS.CreatePassportUser(CountryId);
                m_dummyPuid = ppu.PassportPuid;
            }
            if (this.SignedOwnerPassportPuid == null && this.SignedUserPassportPuid != null)
                this.SignedOwnerPassportPuid = this.SignedUserPassportPuid;

            if (this.SignedUserPassportPuid == null)
                this.SignedUserPassportPuid = PassportUtilities.GenerateSessionToken(m_dummyPuid, Slot.Key);
            if (this.SignedOwnerPassportPuid == null)
                this.SignedOwnerPassportPuid = PassportUtilities.GenerateSessionToken(m_dummyPuid, Slot.Key);


            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLXeCreateLiveAccountResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }
}
