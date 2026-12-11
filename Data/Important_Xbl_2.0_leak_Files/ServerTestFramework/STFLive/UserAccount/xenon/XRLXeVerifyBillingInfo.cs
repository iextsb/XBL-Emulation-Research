using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeVerifyBillingInfo : XRLPayload
    {
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;
        public ushort GamertagLength;
        [WireInfo(SizeParam="GamertagLength")]
        public string Gamertag;
        public ushort PhonePrefixLength;
        [WireInfo(SizeParam="PhonePrefixLength")]
        public string PhonePrefix;
        public ushort PhoneNumberLength;
        [WireInfo(SizeParam="PhoneNumberLength")]
        public string PhoneNumber;
        public ushort PhoneExtensionLength;
        [WireInfo(SizeParam="PhoneExtensionLength")]
        public string PhoneExtension;
        public ushort PostalCodeLength;
        [WireInfo(SizeParam="PostalCodeLength")]
        public string PostalCode;
        public ushort CardHolderLength;
        [WireInfo(SizeParam="CardHolderLength")]
        public string CardHolder;
        public ushort CardNumberLength;
        [WireInfo(SizeParam="CardNumberLength")]
        public string CardNumber;

        public XRLXeVerifyBillingInfo()
        {
            this.MachinePuid = 0xfa00000012341234;

            // need to use HTTP auth for web-only requests
            UseHttpAuth = true;

            Slot.titleId = XOn.WEB_TITLE_ID;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeVerifyBillingInfo.ashx";
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int));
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
