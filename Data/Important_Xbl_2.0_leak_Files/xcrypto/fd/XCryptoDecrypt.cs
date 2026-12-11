using System;
using System.Web;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace xonline.server.xcrypto.fd
{
    internal sealed class XCryptoDecrypt : XCryptoOperationBase<XCryptoDecryptRequest>
    {
        protected override XRLObject2 PerformCryptoAction(XCryptoDecryptRequest request, CryptoKey ck)
        {
            XCryptoDecryptResponse response = new XCryptoDecryptResponse();
            response.clear = new XCryptoData(ck.Decrypt(request.cipher.data));
            return response;
        }
    }
}

