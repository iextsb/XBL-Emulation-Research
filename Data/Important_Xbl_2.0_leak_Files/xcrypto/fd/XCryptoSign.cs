using System;
using System.Web;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace xonline.server.xcrypto.fd
{
    internal sealed class XCryptoSign : XCryptoOperationBase<XCryptoSignRequest>
    {
        protected override XRLObject2 PerformCryptoAction(XCryptoSignRequest request, CryptoKey ck)
        {
            XCryptoSignResponse response = new XCryptoSignResponse();
            byte[] sig = ck.Sign(request.sha1.data);
            response.sig = new XCryptoData(sig);
            return response;
        }
    }
}
