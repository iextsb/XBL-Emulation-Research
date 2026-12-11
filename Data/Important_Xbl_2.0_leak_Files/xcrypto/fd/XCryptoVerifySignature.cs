using System;
using System.Web;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace xonline.server.xcrypto.fd
{
    internal sealed class XCryptoVerifySignature : XCryptoOperationBase<XCryptoVerifySignatureRequest>
    {
        protected override XRLObject2 PerformCryptoAction(XCryptoVerifySignatureRequest request, CryptoKey ck)
        {
            XCryptoVerifySignatureResponse response = new XCryptoVerifySignatureResponse();
            byte[] sha1 = request.sha1.data;
            byte[] sig = request.sig.data;
            response.verified = ck.VerifySignature(sha1, sig);
            return response;
        }

    }
}

