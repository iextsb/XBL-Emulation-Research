// 
// XblSamlSecurityTokenAuthenticator.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// SamlSecurityTokenAuthenticator derived class for Saml Token authentication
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

internal class XblSamlSecurityTokenAuthenticator : SamlSecurityTokenAuthenticator
{
    internal XblSamlSecurityTokenAuthenticator( string[] allowedThumbprints ) : base (new SecurityTokenAuthenticator[1] { new X509SecurityTokenAuthenticator(new XblX509CertificateValidator(allowedThumbprints)) }, new TimeSpan(0,5,0) )
    {
        AudienceUriMode = AudienceUriMode.Always;
        IList<string> allowedUris = AllowedAudienceUris;
        allowedUris.Add( XblSamlToken.xbl10_samlissuer );
    }
    
    // -------------------------------------------------------------------------------
    // Implementation public
    // -------------------------------------------------------------------------------

    /// <summary>
    /// General SAML token validation entry point.
    /// </summary>
    /// <param name="allowedThumbprints"></param>
    /// <param name="certDeviceId"></param>
    public void ValidateToken(XblSamlToken xblSamlToken, string certDeviceId)
    {
        SamlSecurityToken samlSecurityToken = xblSamlToken.SecurityToken;
        
        base.ValidateToken(samlSecurityToken);
        
        // Does the client connection certificate match the device for which the token was issued
        string deviceId;
        if (!string.IsNullOrEmpty(certDeviceId) && xblSamlToken.TryGetAttributeValue(XblSamlToken.name_attribute_deviceid, out deviceId))
        {
            if (deviceId != certDeviceId)
            {
                throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_INVALID_CLIENTTHUMBPRINT, "; SAML Claim DeviceID does not match client certificate DeviceId. The token was not issued for this connection certificate. DeviceID {0} Cert DeviceId {1}", deviceId, certDeviceId);
            }
        }

        //general saml validation
        if (XblSamlToken.xbl10_samlmajorversion != xblSamlToken.MajorVersion)
        {
            throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_INVALID_VERSION, "; SAML MajorVersion attribute is {0}, but {1} is expected.", xblSamlToken.MajorVersion, XblSamlToken.xbl10_samlmajorversion);
        }

        if (XblSamlToken.xbl10_samlminorversion != xblSamlToken.MinorVersion)
        {
            throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_INVALID_VERSION, "; SAML MinorVersion attribute is {0}, but {1} is expected.", xblSamlToken.MinorVersion, XblSamlToken.xbl10_samlminorversion);
        }

        if (XblSamlToken.xbl10_samlissuer != xblSamlToken.Issuer)
        {
            throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_INVALID_ISSUER, "; SAML Issuer attribute is {0}, but {1} is expected.", xblSamlToken.Issuer, XblSamlToken.xbl10_samlissuer);
        }

        // There should be only one SamlStatement
        if (1 != samlSecurityToken.Assertion.Statements.Count)
        {
            throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_INVALID_STATEMENT_COUNT, "; SAML Statement count is {0}, but 1 is expected.", samlSecurityToken.Assertion.Statements.Count);
        }

        // It should be of type SamlAttributeStatement
        if (!(samlSecurityToken.Assertion.Statements[0] is System.IdentityModel.Tokens.SamlAttributeStatement))
        {
            throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_INVALID_STATEMENT_TYPE, "; SAML Statement type is {0}, but Type:System.IdentityModel.Tokens.SamlAttributeStatement is expected.", samlSecurityToken.Assertion.Statements[0].GetType());
        }
    }
}

}

