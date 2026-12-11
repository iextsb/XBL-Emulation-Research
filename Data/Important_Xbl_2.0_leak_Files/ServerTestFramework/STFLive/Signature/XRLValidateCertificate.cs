using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography.X509Certificates;

using xonline.common.protocol;
using xonline.common.config;
using System.Security.Cryptography;


namespace ServerTestFramework.LiveService.Signature
{
    public class XRLValidateCertificate : XRLPayload<ValidateCertificateRequest, ValidateCertificateResponse>
    {
        public X509Certificate2 Certificate
        {
            get { return new X509Certificate2(Request.certificate); }
            set { Request.certificate = value.GetRawCertData(); }
        }

        public Byte[] RawCertificate
        {
            get { return Request.certificate; }
            set { Request.certificate = value; }
        }

        public String Xrl
        {
            get { return Request.Xrl; }
        }

        public bool Execute(X509Certificate2 certificate)
        {
            this.Certificate = certificate;

            return Execute();
        }

        public bool Execute(Byte[] rawCertificate)
        {
            this.RawCertificate = rawCertificate;

            return Execute();
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(Interface.xsig));
        }

        public bool ValidateResponse()
        {
            return ValidateResponse(HResult.S_OK, this.Response);
        }

        public bool ValidateResponse(uint expectedResult)
        {
            return ValidateResponse(expectedResult, this.Response);
        }

        public bool ValidateResponse(uint expectedResult, ValidateCertificateResponse response)
        {
            // Check the HResult
            if (response.hr != expectedResult)
            {
                Global.RO.Error(string.Format("Unexpeced HResult returned.  Expected 0x{0:X}, Got 0x{1:X}", expectedResult, response.hr));
                return false;
            }

            int validUntilMinutes = Config.GetIntSetting("signature_validateCertificateValidUntilMinutes");

            DateTime validUntilExpected = DateTime.UtcNow.AddMinutes(validUntilMinutes);
            TimeSpan diff = (response.validUntil - validUntilExpected).Duration();

            // Check if the expected time is different than the actual time by more than a minute
            if (diff.TotalSeconds > 60)
            {
                Global.RO.Error("Unexpected ValidUntil DateTime.  Expected: {0}, Actual: {1}", validUntilExpected, response.validUntil);
                return false;
            }

            return true;
        }
    }
}
