using System;
using System.Net;
using System.IO;
using System.Collections;
using System.Security.Cryptography;
using System.Globalization;
using ServerTestFramework;
using xonline.common.config;
using xonline.common.protocol;

namespace ServerTestFramework.LiveService.XCrypto
{
    public class XRLXCryptoVerifyConsolePak : XRLPayload<XCryptoVerifyConsolePakRequest, XCryptoVerifyConsolePakResponse>
    {
        public override bool Execute()
        {
            return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xcrypto_int));
        }
    }
}