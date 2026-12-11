using System;
using System.Web;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace xonline.server.xcrypto.fd
{
    internal sealed class XCryptoEncrypt : XCryptoOperationBase<XCryptoEncryptRequest>
    {
        protected override XRLObject2 PerformCryptoAction(XCryptoEncryptRequest request, CryptoKey ck)
        {
            XCryptoEncryptResponse response = new XCryptoEncryptResponse();
            response.cipher = new XCryptoData(ck.Encrypt(request.clear.data));
            return response;
        }
    }
}
