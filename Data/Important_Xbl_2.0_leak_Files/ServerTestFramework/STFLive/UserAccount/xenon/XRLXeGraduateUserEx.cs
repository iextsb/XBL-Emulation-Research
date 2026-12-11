//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

using System;
using System.IO;
using System.Net;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGraduateUserExRequest : XRLPayload
    {
        [XRLPayloadFld(IsMPuid = true)]
        public ulong MachinePuid;

        // The xuid of the new dependent
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserPuid;

        public AddressInfoData AddressInfo;

        public PhoneInfoData PhoneInfo;

        public byte PaymentInstrumentType = 0;

        public CreditCardInfoDataEx CreditCardInfoEx;

        public DirectDebitInfoDataEx DirectDebitInfoEx;

        public XRLXeGraduateUserExRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeGraduateUserEx.ashx";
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
            int class_size = this.Size();
            MemoryStream memory_stream = new MemoryStream(class_size);
            WriteStream(memory_stream);

            Console.WriteLine("XRLXeGraduateUserExRequest Called...");

            byte[] httpHeader = GenerateHttpHeader(endPoint, memory_stream);
            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();

            Console.WriteLine("HTTP Header: {0}", new string(AE.GetChars(httpHeader)));

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, memory_stream);

            Console.WriteLine("XRLXeGraduateUserExRequest Internal Execute Returned {0}", bRet);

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
