using System;
using System.ComponentModel;
using System.Web;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.xcrypto;
using xonline.common.installer;

[assembly: XomIisInstallerAttribute(Interface.xcrypto_int)]
[assembly: ConfigAttribute(xonline.common.config.Component.xcrypto)]

namespace xonline.server.xcrypto.fd
{
    internal abstract class XCryptoOperationBase<TRequest> : IHttpHandler
        where TRequest : XCryptoRequestBase, new()
    {
        ///
        /// Breakpoint: xonline.server.xcrypto.fd.XCryptoSign.ProcessRequest
        ///
        public void ProcessRequest(HttpContext context)
        {
            uint hr = HResult.S_OK;
            bool bSuccess = false;

            try
            {
                CallSource.Check(VirtualInterface.xcrypto_int);

                TRequest request = new TRequest();
                request.ReadFromRequest(context.Request);

                CryptoKey ck = CryptoKeyCache.Cache.GetCryptoKey((EContainerClasses)request.containerClass);
                XRLObject2 response = PerformCryptoAction(request, ck);
                XRLUtil.SetXRLResponse(context.Response, XOService.Crypto, hr, response);
                
                bSuccess = true;
            }
            catch(Exception e)
            {
                throw new XRLException( HResult.XONLINE_E_XCRYPTO_REQUEST_FAILED, 
                                        XEvent.Id.XCRYPTO_REQUEST_FAILED, 
                                        e,
                                        "{0} request failed.  See inner exception for reason.",
                                        typeof(TRequest).Name );
            }
            finally
            {
                string logString = String.Format("{0}|{1}", 
                        typeof(TRequest).Name,
                        bSuccess
                        );

                Xom.Trace(XomAreaName.XCrypto, LogLevel.L_LOW, logString);
                Xom.Log(XomAreaName.log, logString);
            }
        }

        ///
        /// Can this instance be reusable?
        /// Since we hold no state in these requests, the answer is yes.
        ///
        public bool IsReusable { get { return true; } }

        protected abstract XRLObject2 PerformCryptoAction(TRequest request, CryptoKey ck);
    }
}

