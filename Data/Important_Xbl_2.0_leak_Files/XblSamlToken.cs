// 
// XblSamlToken.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Wrapper class for Xbl1.0 Saml Token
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

public class XblSamlToken
{
    public const int xbl10_samlmajorversion     = 1;
    public const int xbl10_samlminorversion     = 1;
    public const string xbl10_samlissuer        = "http://sts.xboxlive.com";
    public const string ns_attribute_claims     = "http://xboxlive.com/claims";

    public const string subject_name_machine    = "XboxLive Machine security ticket";
    public const string subject_name_partner    = "XboxLive Partner security ticket";
    public const string subject_name_user       = "XboxLive User security ticket";
    
    public const string name_attribute_platformtype     = "PlatformType";
    public const string name_attribute_machineid        = "MachineID";
    public const string name_attribute_deviceid         = "DeviceID";
    public const string name_attribute_clientversion    = "ClientVersion";
    public const string name_attribute_titleid          = "TitleID";
    public const string name_attribute_titleversion     = "TitleVersion";
    public const string name_attribute_puid0 = "Puid0";
    public const string name_attribute_cid0 = "CID0";
    public const string name_attribute_xuid0 = "Xuid0";
    public const string name_attribute_gamertag0 = "Gamertag0";
    public const string name_attribute_tier0 = "Tier0";
    public const string name_attribute_country0 = "Country0";
    public const string name_attribute_privileges0 = "Privileges0";
    public const string name_attribute_partnerid0 = "PartnerID0";

    // Base strings, for iterating over all slots.
    public const string name_attribute_puid = "Puid{0}";
    public const string name_attribute_cid = "CID{0}";
    public const string name_attribute_xuid = "Xuid{0}";
    public const string name_attribute_gamertag = "Gamertag{0}";
    public const string name_attribute_tier = "Tier{0}";
    public const string name_attribute_country = "Country{0}";
    public const string name_attribute_privileges = "Privileges{0}";
    public const string name_attribute_partnerid = "PartnerID{0}";

    // Attributes
    protected SamlSecurityToken _samlSecurityToken;
    protected Dictionary<string, string> _claims = new Dictionary<string, string>();
    
    // Constructor
    public XblSamlToken( string samlToken )
    {
        _samlSecurityToken = XblSamlToken.GetTokenFromString(samlToken);

        // Populate the dictionary from token Attributes
        IList<SamlAttribute> samlAttributes = ((SamlAttributeStatement)_samlSecurityToken.Assertion.Statements[0]).Attributes;
        
        foreach ( SamlAttribute samlAttribute in samlAttributes )
        {
            _claims.Add(samlAttribute.Name, samlAttribute.AttributeValues[0]);
        }
        
    }

    // Properties
    public IList<SamlAttribute> Attributes
    {
        get {
            return ((SamlAttributeStatement)_samlSecurityToken.Assertion.Statements[0]).Attributes;
        }
    }

    public bool IsMachineTicket
    {
        get { 
            return (subject_name_machine==SubjectName);
        }
    }

    public bool IsPartnerTicket
    {
        get { 
            return (subject_name_partner==SubjectName);
        }
    }
    
    public bool IsUserTicket
    {
        get { 
            return (subject_name_user==SubjectName);
        }
    }
    
    public string Issuer
    {
        get {
            return _samlSecurityToken.Assertion.Issuer;
        }
    }
    
    public int MajorVersion
    {
        get {
            return _samlSecurityToken.Assertion.MajorVersion;
        }
    }
    
    public int MinorVersion
    {
        get {
            return _samlSecurityToken.Assertion.MinorVersion;
        }
    }
    
    public DateTime NotBefore
    {
        get {
            return _samlSecurityToken.Assertion.Conditions.NotBefore;
        }
    }

    public SamlSecurityToken SecurityToken
    {
        get {
            return _samlSecurityToken;
        }
    }
    
    public SamlSubject Subject
    {
        get {
            return ((SamlSubjectStatement)_samlSecurityToken.Assertion.Statements[0]).SamlSubject;
        }
    }

    public string SubjectName
    {
        get {
            return ((SamlSubjectStatement)_samlSecurityToken.Assertion.Statements[0]).SamlSubject.Name;
        }
    }
    
    public DateTime ValidTo
    {
        get {
            return _samlSecurityToken.ValidTo;
        }
    }

    // -------------------------------------------------------------------------------
    // Implementation static public
    // -------------------------------------------------------------------------------

    // -------------------------------------------------------------------------------
    // GetCertificateBySubjectName
    //
    // Used for SAML Token signing
    // -------------------------------------------------------------------------------
    static public X509Certificate2Collection GetCertificateBySubjectName(string certSubject, bool isPrivateKeyRequired, bool thereCanBeOnlyOne)
    {
        X509Certificate2Collection certificates;
        X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
        
        store.Open(OpenFlags.ReadOnly);
        
        try
        {
            // Find the certificate that matches the subject
            certificates = store.Certificates.Find(X509FindType.FindBySubjectName, certSubject, false);
            // Make sure this list doesn't include any "near" matches
            for (int i = 0; i < certificates.Count; )
            {
                X509Certificate2 cert = certificates[i];
                string name = cert.SubjectName.Name;
                string commonName;

                int startCommonName = name.IndexOf("CN=") + 3;
                int endCommonName = name.IndexOf(",", startCommonName);
                if (-1 == endCommonName)
                {
                    commonName = name.Substring(startCommonName);
                }
                else
                {
                    commonName = name.Substring(startCommonName, endCommonName - startCommonName);
                }

                // Now check for an exact match on the name
                if (!string.Equals(certSubject, commonName, StringComparison.OrdinalIgnoreCase))
                {
                    certificates.RemoveAt(i);
                    cert.Reset();
                }
                else
                {
                    i++;
                }
            }
        }
        finally
        {
            store.Close();
        }
        if (certificates == null || certificates.Count == 0)
            throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_CERT_CONFIG, "No certificates with subject {0} were found in the specified store ", certSubject);
        if (certificates.Count > 1 && thereCanBeOnlyOne)
            throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_CERT_CONFIG, "Multiple certificates with subject {0} were found in the specified store ", certSubject);
        if (isPrivateKeyRequired)
        {
            foreach (X509Certificate2 certificate in certificates)
            {
                if (!certificate.HasPrivateKey)
                {
                    throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_CERT_CONFIG, "Certificate with subject {0} doesn't have a private key", certSubject);
                }
            }
        }

        return certificates;
    }
    
    // -------------------------------------------------------------------------------
    // GetTokenFromString 
    //
    // Validates a string is in fact a SAML Token and returns the Token as read from 
    // the string.
    // -------------------------------------------------------------------------------
    public static SamlSecurityToken GetTokenFromString(
        string samlToken)
    {
        //SamlUtilInit();
        SecurityTokenResolver outOfBandTokenResolver = SecurityTokenResolver.CreateDefaultSecurityTokenResolver(new ReadOnlyCollection<SecurityToken>( new List<SecurityToken>() ), false);
        SamlSerializer serializer = new SamlSerializer();

        using (XmlReader reader = XmlReader.Create(new StringReader(samlToken)))
        {
            //this validates the signature and time windows, as well as format of conditions and attributes
            return serializer.ReadToken(reader, WSSecurityTokenSerializer.DefaultInstance, outOfBandTokenResolver);
        }
    }

    // -------------------------------------------------------------------------------
    // Implementation public
    // -------------------------------------------------------------------------------

    public string GetAttributeValue( string name )
    {
        return _claims[name];
    }

    // -------------------------------------------------------------------------------
    // TryGetAttributeValue 
    //
    // Gets the value associated with the specified key.
    // -------------------------------------------------------------------------------
    public bool TryGetAttributeValue( string name, out string value )
    {
        return _claims.TryGetValue(name, out value);
    }

    /// <summary>
    /// General SAML token validation entry point.
    /// </summary>
    /// <param name="allowedThumbprints"></param>
    /// <param name="clientCertThumbprint"></param>
    public void Validate(string[] allowedThumbprints, string certDeviceId)
    {
        XblSamlSecurityTokenAuthenticator xblSamlSecurityTokenAuthenticator = new XblSamlSecurityTokenAuthenticator( allowedThumbprints );
        
        xblSamlSecurityTokenAuthenticator.ValidateToken(this, certDeviceId);
    }

    /// <summary>
    /// This Validate entry point is specific to WM7 traffic through the AuthSG.
    /// </summary>
    /// <param name="certificateAuthority"></param>
    /// <param name="clientCertThumbprint"></param>
    public void Validate(X509Certificate2Collection certificateAuthorities, string certDeviceId )
    {
        string[] allowedThumbprints = new string[certificateAuthorities.Count];
        int i=0;
        foreach (X509Certificate2 certificateAuthority in certificateAuthorities)
        {
            allowedThumbprints[i] = certificateAuthority.Thumbprint;
            i++;
        }

        Validate( allowedThumbprints, certDeviceId);
        
        // Make sure the platform type is consistent with the claims
        if (XOn.XPLT_MOBILE != byte.Parse(GetAttributeValue(XblSamlToken.name_attribute_platformtype)))
        {
            string value;
            if (TryGetAttributeValue(XblSamlToken.name_attribute_machineid, out value))
            {
                throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_INVALID_PLATFORMTYPE, "; SAML Claim MachineID found PlatformType claim must be MOBILE.  MachineID {0} PlatformType {1}", value, GetAttributeValue(XblSamlToken.name_attribute_platformtype));
            }
            if (TryGetAttributeValue(XblSamlToken.name_attribute_deviceid, out value))
            {
                throw new XblException(HResult.XONLINE_E_XBOXLIVETOKEN_INVALID_PLATFORMTYPE, "; SAML Claim DeviceID found PlatformType claim must be MOBILE.  DeviceID {0} PlatformType {1}", value, GetAttributeValue(XblSamlToken.name_attribute_platformtype));
            }
        }
    }
    
}

}

