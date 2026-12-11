// 
// XblX509CertificateValidator.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// X509CertificateValidator derived class for Saml Token certificate validation
//

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IdentityModel.Selectors;
using System.IdentityModel.Tokens;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel.Security;
using System.Text;
using System.Xml;

using xonline.common.exceptions;

namespace xonline.common.service
{

internal class XblX509CertificateValidator : X509CertificateValidator
{
    protected string[] _allowedThumbprints;
    
    public XblX509CertificateValidator(string[] allowedThumbprints)
    {
        _allowedThumbprints = allowedThumbprints;
    }
    
    // -------------------------------------------------------------------------------
    // Implementation public
    // -------------------------------------------------------------------------------

    public override void Validate(X509Certificate2 certificate)
    {
        // Is this token signed with the right certificate?
        bool isValid = false;
        foreach (string thumbprint in _allowedThumbprints)
        {
            if (0 == string.Compare(thumbprint, certificate.Thumbprint, true))
            {
                isValid = true;
                break;
            }
        }

        if (!isValid)
        {
            StringBuilder message = new StringBuilder();

            message.AppendFormat("; SAML Assertion SigningToken was {0}, but one of the following was expected:", certificate.Thumbprint);
            foreach(string thumbprint in _allowedThumbprints)
            {
                message.AppendFormat("\r\n\t{0}", thumbprint);
            }

            throw new SecurityTokenValidationException(message.ToString());
        }
    }
}
}



