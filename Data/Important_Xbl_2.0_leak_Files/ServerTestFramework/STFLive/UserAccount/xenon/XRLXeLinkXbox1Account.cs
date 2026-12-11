using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeLinkXbox1Account : XRLPayload
    {
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;
        [XRLPayloadFld(IsTitleId=true)]
        public uint TitleId = 0;
        public ushort GamertagLength;
        [WireInfo(SizeParam="GamertagLength")]
        public string Gamertag;
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedUserPassportPuid;
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedOwnerPassportPuid;
        public PhoneInfoData PhoneInfo;
        public ushort PostalCodeLength;
        [WireInfo(SizeParam="PostalCodeLength")]
        public string PostalCode;
        public ushort CardHolderLength;
        [WireInfo(SizeParam="CardHolderLength")]
        public string CardHolder;
        public ushort CardNumberLength;
        [WireInfo(SizeParam="CardNumberLength")]
        public string CardNumber;

        public XRLXeLinkXbox1Account()
        {
            // default values
            this.Slot.SetClientType(FakeSG.CSGInfo.ClientType.Xenon);
            this.PhoneInfo = new PhoneInfoData();
            this.MachinePuid = 0xfa00000012341234;
            this.TitleId = XOn.XENON_DASH_TITLE_ID;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeLinkXbox1Account.ashx";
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
