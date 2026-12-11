//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

using System.IO;
using System.Net;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeUpdatePaymentInstrumentEx : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsMPuid = true)]
        public ulong MachinePuid;
        public ushort PaymentInstrumentIdLength = 0;
        [WireInfo(SizeParam = "PaymentInstrumentIdLength")]
        public string PaymentInstrumentId;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public CreditCardInfoDataEx CreditCardInfoEx;
        public DirectDebitInfoDataEx DirectDebitInfoEx;

        public XRLXeUpdatePaymentInstrumentEx()
        {
            this.MachinePuid = 0xfa00000012341234;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeUpdatePaymentInstrumentEx.ashx";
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
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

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
