using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel.Security;
using System.Text;
using System.Xml;

using xonline.common.service;
using xonline.common.config;

//using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.STS
{
    public static class STSUtil
    {
        #region Certificates

        private const string StsCertificateIdentifier = "sts.xboxlive.com";

        /// <summary>
        /// Gets the STS signing certificate as defined by the site.xml file.
        /// </summary>
        /// <returns>An X509Certificate2 containing the certificate.</returns>
        public static X509Certificate2 GetStsSigningCertificate ()
        {
            // find site.xml
            string secure_unc = Config.GetSetting(Setting.setup_secureUNC);
            string site_xml_path = Path.Combine(secure_unc, "site.xml");

            if (!File.Exists(site_xml_path))
            {
                throw new InvalidOperationException("Cannot find site.xml in secure share (" + site_xml_path + ").");
            }

            XmlDocument site_xml = new XmlDocument();
            site_xml.Load(site_xml_path);

            // get STS xml elements
            XmlNode sts_element = site_xml.SelectSingleNode("/Site/Certificates/SSLCert[@Identifier='" +
                StsCertificateIdentifier + "']");

            if (sts_element == null)
            {
                throw new InvalidDataException("Cannot find the STS SSLCert in site.xml (" + site_xml_path + ").");
            }

            XmlNode file_attr = sts_element.SelectSingleNode("@File");

            if (file_attr == null)
            {
                throw new InvalidDataException("Cannot find the STS SSLCert in site.xml (" + site_xml_path + ").");
            }

            XmlNode password_element = sts_element.SelectSingleNode("Password");

            // bring it together
            string cert_path = Path.Combine(secure_unc, file_attr.Value);
            string password = (password_element == null ? "" : password_element.InnerText);

            return new X509Certificate2(cert_path, password);
        }

        #endregion

        #region GetSecurityTicket

        public class GetSecurityTicketParameters
        {
            // Subject
            public string SubjectFormat;
            public string SubjectQualifier;
            public string SubjectName;

            // Machine Claims
            public string PlatformType;
            public string MachineID;
            public string DeviceID;
            public string ClientVersion;
            public string TitleID;
            public string TitleVersion;
            public string Puid0;
            public string CID0;

            // User Claims
            public bool GenerateUserClaims;
            public string[] Xuid = new string[4];
            public string[] Gamertag = new string[4];
            public string[] Tier = new string[4];
            public string[] Country = new string[4];
            public string[] Privileges = new string[4];
            // Convenience Accessors for UserInfo
            public string Xuid0 { get { return Xuid[0]; } set { Xuid[0] = value; } }
            public string Gamertag0 { get { return Gamertag[0]; } set { Gamertag[0] = value; } }
            public string Tier0 { get { return Tier[0]; } set { Tier[0] = value; } }
            public string Country0 { get { return Country[0]; } set { Country[0] = value; } }
            public string Privileges0 { get { return Privileges[0]; } set { Privileges[0] = value; } }

            // Conditions, etc
            public DateTime NotBefore;
            public DateTime NotAfter;
            public string AssertionID;
            public string Issuer;
            public string Audience;

            // Security
            public X509Certificate2 Certificate;
            public SigningCredentials Credentials;

            public static Byte DefaultPlatformType = XOn.XPLT_MOBILE;

            public GetSecurityTicketParameters() : this(DefaultPlatformType) { }

            public GetSecurityTicketParameters(Byte platformType)
            {
                SetDefaults(platformType);
            }

            /// <summary>
            /// Creates a set of GetSecurityTicketParameters based of the 
            /// values of an existing set of parameters.
            /// </summary>
            /// <param name="otherParams">The set of parameters to copy</param>
            public GetSecurityTicketParameters(GetSecurityTicketParameters otherParams)
            {
                // Subject
                SubjectFormat = otherParams.SubjectFormat;
                SubjectQualifier = otherParams.SubjectQualifier;
                SubjectName = otherParams.SubjectName;

                // Machine Claims
                PlatformType = otherParams.PlatformType;
                MachineID = otherParams.MachineID;
                DeviceID = otherParams.DeviceID;
                ClientVersion = otherParams.ClientVersion;
                TitleID = otherParams.TitleID;
                TitleVersion = otherParams.TitleVersion;
                Puid0 = otherParams.Puid0;
                CID0 = otherParams.CID0;

                // User Claims
                GenerateUserClaims = otherParams.GenerateUserClaims;
                for (int i = 0; i < 4; i++)
                {
                    Xuid[i] = otherParams.Xuid[i];
                    Gamertag[i] = otherParams.Gamertag[i];
                    Tier[i] = otherParams.Tier[i];
                    Country[i] = otherParams.Country[i];
                    Privileges[i] = otherParams.Privileges[i];
                }

                // Conditions, etc
                NotBefore = otherParams.NotBefore;
                NotAfter = otherParams.NotAfter;
                AssertionID = otherParams.AssertionID;
                Issuer = otherParams.Issuer;
                Audience = otherParams.Audience;
            }

            public void SetDefaults()
            {
                SetDefaults(DefaultPlatformType);
            }

            public virtual void SetDefaults(Byte platformType)
            {
                SubjectFormat = "/xboxlive/nameFormat";
                SubjectQualifier = "Microsoft-NameQualifier-domain";
                SubjectName = XblSamlToken.subject_name_user;

                PlatformType = platformType.ToString();
                ulong machineBase = 0;
                switch (platformType)
                {
                    case XOn.XPLT_MOBILE:
                        machineBase = XOn.XboxId.MobileMachineBase;
                        ClientVersion = "1";
                        TitleID = "584D07D6";
                        TitleVersion = "0";
                        break;
                    case XOn.XPLT_XBOX360:
                        machineBase = XOn.XboxId.XenonMachineBase;
                        ClientVersion = "8159";
                        TitleID = "FFFE07D1";
                        TitleVersion = "8159";
                        break;
                    case XOn.XPLT_PC:
                        machineBase = XOn.XboxId.PcMachineBase;
                        ClientVersion = "1";
                        TitleID = "4D530054";
                        TitleVersion = "0";
                        break;
                    case XOn.XPLT_WEB:
                        machineBase = XOn.XboxId.XboxComMachineBase;
                        ClientVersion = "1";
                        TitleID = "DEADBEEF";
                        TitleVersion = "0";
                        break;
                    default:
                        throw new ArgumentException("Invalid PlatformType: " + platformType);
                }
                MachineID = (machineBase + 1).ToString();
                byte[] temp = new byte[32];
                RandomEx.GlobalRandGen.NextBytes(temp);
                DeviceID = Convert.ToBase64String(temp);

                Puid0 = RandomEx.GlobalRandGen.NextUlong().ToString();
                CID0 = RandomEx.GlobalRandGen.NextUlong().ToString();

                GenerateUserClaims = true;
                Xuid[0] = (XOn.XboxId.UserBase + 1).ToString();
                Gamertag[0] = "DefaultGamertag";
                Tier[0] = "6";
                Country[0] = "1";  // TODO: Change to US
                Privileges[0] = "1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,18,19,20,21,25,26,27,28,29,30,31," +
                    "220,223,224,226,227,228,229,230,231,234,237,238,240,242,243,244,245,246,247,248,249,250,251,252,253,254,255";

                NotBefore = DateTime.UtcNow;
                NotAfter = DateTime.UtcNow.AddMinutes(60);
                AssertionID = String.Format("SamlSecurityToken-{0}", Guid.NewGuid().ToString());
                Issuer = "http://sts.xboxlive.com";
                Audience = "http://sts.xboxlive.com";
            }

            public void SetDefaultsForSecurityToken(Byte platformType)
            {
                SetDefaults(platformType);

                this.SubjectName = String.Format("0x{0:X16}", Xuid0);
                this.PlatformType = String.Format("0x{0:X2}", platformType);
                this.MachineID = String.Format("0x{0:X16}", ulong.Parse(this.MachineID));
                this.ClientVersion = String.Format("0x{0:X8}", uint.Parse(this.ClientVersion));
                this.TitleID = String.Format("0x{0:X8}", uint.Parse(this.TitleID));
                this.TitleVersion = String.Format("0x{0:X8}", uint.Parse(this.TitleVersion));

                this.Xuid0 = String.Format("0x{0:X16}", ulong.Parse(this.Xuid0));
                this.Tier0 = String.Format("0x{0:X2}", byte.Parse(this.Tier0));
                this.Country0 = String.Format("0x{0:X2}", byte.Parse(this.Country0));
            }
        }

        /// <summary>
        /// Creates a security ticket in the same way that a call to GetSecurityTicket would.
        /// </summary>
        /// <param name="param">The values to use when creating the security ticket.</param>
        /// <returns>A string representation of the security ticket.</returns>
        public static string GetSecurityTicket(GetSecurityTicketParameters param)
        {
            // Create SAML attribute statement 
            SamlAttributeStatement samlAttributeStatement = new SamlAttributeStatement();

            // Create SAML subject 
            GenerateSamlSubject(samlAttributeStatement, param);

            // SAML attributes
            // Machine Claims
            GenerateMachineClaims(samlAttributeStatement, param);

            // User Claims
            if (param.GenerateUserClaims)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!String.IsNullOrEmpty(param.Xuid[i]))
                    {
                        GenerateUserClaims(samlAttributeStatement, param, i);
                    }
                }
            }

            SamlSecurityToken samlToken = GenerateSAMLToken(samlAttributeStatement, param);

            StringBuilder stringSamlToken = new StringBuilder();
            XmlWriter xWriter = XmlWriter.Create(stringSamlToken);

            WSSecurityTokenSerializer.DefaultInstance.WriteToken(xWriter, samlToken);

            return stringSamlToken.ToString();
        }

        private static void GenerateSamlSubject(SamlAttributeStatement samlAttributeStatement, GetSecurityTicketParameters param)
        {
            samlAttributeStatement.SamlSubject = new SamlSubject(param.SubjectFormat, param.SubjectQualifier, param.SubjectName);
        }

        private static void GenerateMachineClaims(SamlAttributeStatement samlAttributeStatement, GetSecurityTicketParameters param)
        {
            // PlatformType 
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_platformtype, XblSamlToken.ns_attribute_claims, param.PlatformType);

            // MachinePuid will be 0 for platformType == XOn.XPLT_WEB_GAMES
            if (param.MachineID != null)
            {
                // MachineID
                AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_machineid, XblSamlToken.ns_attribute_claims, param.MachineID);
            }

            // DeviceID will be 0 for platformType == XOn.XPLT_WEB_GAMES
            if (param.DeviceID != null)
            {
                // DeviceID
                AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_deviceid, XblSamlToken.ns_attribute_claims, param.DeviceID);
            }

            // ClientVersion
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_clientversion, XblSamlToken.ns_attribute_claims, param.ClientVersion);

            // TitleID
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_titleid, XblSamlToken.ns_attribute_claims, param.TitleID);

            // TitleVersion
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_titleversion, XblSamlToken.ns_attribute_claims, param.TitleVersion);

            // Puid0
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_puid0, XblSamlToken.ns_attribute_claims, param.Puid0);

            // CID0
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_cid0, XblSamlToken.ns_attribute_claims, param.CID0);
        }

        private static void GenerateUserClaims(SamlAttributeStatement samlAttributeStatement, GetSecurityTicketParameters param, Int32 userIndex)
        {
            // Xuid0
            AddSamlAttribute(samlAttributeStatement, String.Format(XblSamlToken.name_attribute_xuid, userIndex), XblSamlToken.ns_attribute_claims, param.Xuid[userIndex]);

            // Gamertag0
            AddSamlAttribute(samlAttributeStatement, String.Format(XblSamlToken.name_attribute_gamertag, userIndex), XblSamlToken.ns_attribute_claims, param.Gamertag[userIndex]);

            // Tier0
            AddSamlAttribute(samlAttributeStatement, String.Format(XblSamlToken.name_attribute_tier, userIndex), XblSamlToken.ns_attribute_claims, param.Tier[userIndex]);

            // Country0
            AddSamlAttribute(samlAttributeStatement, String.Format(XblSamlToken.name_attribute_country, userIndex), XblSamlToken.ns_attribute_claims, param.Country[userIndex]);

            // Privileges0
            AddSamlAttribute(samlAttributeStatement, String.Format(XblSamlToken.name_attribute_privileges, userIndex), XblSamlToken.ns_attribute_claims, param.Privileges[userIndex]);
        }

        private static SamlSecurityToken GenerateSAMLToken(SamlAttributeStatement samlAttributeStatement, GetSecurityTicketParameters param)
        {
            // Create the SAML statement Enumerable with one statement. 
            List<SamlStatement> samlStatements = new List<SamlStatement>();
            samlStatements.Add(samlAttributeStatement);

            // Create the SAML Conditions and SAML assertion 
            SamlConditions samlConditions = new SamlConditions(param.NotBefore, param.NotAfter);
            if (param.Audience != null)
            {
                SamlAudienceRestrictionCondition samlAudienceRestriction = new SamlAudienceRestrictionCondition();
                samlAudienceRestriction.Audiences.Add(new Uri(param.Audience));
                samlConditions.Conditions.Add(samlAudienceRestriction);
            }

            SamlAssertion samlAssertion = new SamlAssertion(param.AssertionID, param.Issuer, param.NotBefore, samlConditions, null, samlStatements);

            samlAssertion.SigningCredentials = CreateSigningCredentials(param);

            // Create the SAML Token 
            SamlSecurityToken samlToken = new SamlSecurityToken(samlAssertion);

            return samlToken;
        }

        private static SigningCredentials CreateSigningCredentials(GetSecurityTicketParameters param)
        {
            if (param.Credentials != null)
            {
                return param.Credentials;
            }

            // The private key contained in the certificate will be used to sign the token.
            X509AsymmetricSecurityKey signingKey = new X509AsymmetricSecurityKey(param.Certificate);

            // 
            // Signing credentials are consisted 
            // of private key in the certificate (see above), 
            // the signature algorithm, security algortihm and key identifier. 
            return new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha1Signature, SecurityAlgorithms.Sha1Digest,
                new SecurityKeyIdentifier(new X509RawDataKeyIdentifierClause(param.Certificate)));
        }

        private static void AddSamlAttribute(SamlAttributeStatement samlAttributeStatement, String attributeName, String attributeNamespace, String attributeValue)
        {
            SamlAttribute samlAttribute = new SamlAttribute();
            samlAttribute.Name = attributeName;
            samlAttribute.Namespace = attributeNamespace;
            samlAttribute.AttributeValues.Add(attributeValue);

            samlAttributeStatement.Attributes.Add(samlAttribute);
        }

        #endregion

        #region GetPartnerSecurityTicket

        /// <summary>
        /// Derive from GetSecurityTicketParameters for ease of compatibility with other functions.
        /// Most of the fields aren't used.
        /// </summary>
        public class GetPartnerSecurityTicketParameters : GetSecurityTicketParameters
        {
            public override void SetDefaults (byte platformType)
            {
                base.SetDefaults(platformType);

                SubjectName = XblSamlToken.subject_name_partner;
            }
        }

        /// <summary>
        /// Creates a security ticket in the same way that a call to GetPartnerSecurityTicket would.
        /// </summary>
        /// <param name="param">The values to use when creating the security ticket.</param>
        /// <returns>A string representation of the security ticket.</returns>
        public static string GetPartnerSecurityTicket (GetPartnerSecurityTicketParameters param)
        {
            // Create SAML attribute statement 
            SamlAttributeStatement samlAttributeStatement = new SamlAttributeStatement();

            // Create SAML subject 
            GenerateSamlSubject(samlAttributeStatement, param);

            // SAML attributes
            // Machine Claims
            GeneratePartnerClaims(samlAttributeStatement, param);

            SamlSecurityToken samlToken = GenerateSAMLToken(samlAttributeStatement, param);

            StringBuilder stringSamlToken = new StringBuilder();
            XmlWriter xWriter = XmlWriter.Create(stringSamlToken);

            WSSecurityTokenSerializer.DefaultInstance.WriteToken(xWriter, samlToken);

            return stringSamlToken.ToString();
        }

        private static void GeneratePartnerClaims (SamlAttributeStatement samlAttributeStatement, GetPartnerSecurityTicketParameters param)
        {
            // TitleID
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_titleid, XblSamlToken.ns_attribute_claims, param.TitleID);

            // TitleVersion
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_titleversion, XblSamlToken.ns_attribute_claims, param.TitleVersion);

            // PartnerID0
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_partnerid0, XblSamlToken.ns_attribute_claims, param.Xuid0);

            // Gamertag0
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_gamertag0, XblSamlToken.ns_attribute_claims, param.Gamertag0);
        }

        #endregion
    }

    public class SamlTokenParameters
    {
        public String SubjectFormat;
        public String SubjectQualifier;
        public String SubjectName;

        // Machine Claims
        public Byte? PlatformType;
        public UInt64? MachineID;
        public UInt64? DeviceID;
        public UInt32? ClientVersion;
        public UInt32? TitleID;
        public UInt32? TitleVersion;
        public UInt64? Puid0;
        public UInt64? CID0;
        public UInt64? PartnerId0; // For partner security ticket
        public String Gamertag0; // For partner security ticket

        // User Claims
        public bool GenerateUserClaims;
        public UInt64[] Xuid; // Required
        public String[] Gamertag;
        public Byte?[] Tier;
        public Byte?[] Country;
        public Byte[][] Privileges;

        // Conditions, etc
        public DateTime NotBefore;
        public DateTime NotAfter;
        public String Audience;
        public String AssertionID;
        public String Issuer;

        // Security
        public X509Certificate2 Certificate;
        public SigningCredentials Credentials;

        public static Byte DefaultPlatformType = XOn.XPLT_MOBILE;

        public SamlTokenParameters()
        {
            SetDefaults();
        }

        public SamlTokenParameters(byte platformType)
        {
            SetDefaults(platformType);
        }

        public SamlTokenParameters(SamlTokenParameters otherParams)
        {
            this.SubjectFormat = otherParams.SubjectFormat;
            this.SubjectQualifier = otherParams.SubjectQualifier;
            this.SubjectName = otherParams.SubjectName;

            this.PlatformType = otherParams.PlatformType;
            this.MachineID = otherParams.MachineID;
            this.DeviceID = otherParams.DeviceID;
            this.ClientVersion = otherParams.ClientVersion;
            this.TitleID = otherParams.TitleID;
            this.TitleVersion = otherParams.TitleVersion;
            this.Puid0 = otherParams.Puid0;
            this.CID0 = otherParams.CID0;
            this.PartnerId0 = otherParams.PartnerId0; // For partner security ticket
            this.Gamertag0 = otherParams.Gamertag0; // For partner security ticket

            this.GenerateUserClaims = otherParams.GenerateUserClaims;
            this.Xuid = new UInt64[4]; // Required
            this.Gamertag = new String[4]; // Required
            this.Tier = new Byte?[4]; // Required
            this.Country = new Byte?[4]; // Required
            this.Privileges = new Byte[4][]; // Required
            for (int samlSlot = 0; samlSlot < 4; samlSlot++)
            {
                this.Xuid[samlSlot] = otherParams.Xuid[samlSlot];
                this.Gamertag[samlSlot] = otherParams.Gamertag[samlSlot];
                this.Tier[samlSlot] = otherParams.Tier[samlSlot];
                this.Country[samlSlot] = otherParams.Country[samlSlot];
                this.Privileges[samlSlot] = otherParams.Privileges[samlSlot];
            }

            this.NotBefore = otherParams.NotBefore;
            this.NotAfter = otherParams.NotAfter;
            this.Audience = otherParams.Audience;
            this.AssertionID = otherParams.AssertionID;
            this.Issuer = otherParams.Issuer;

            this.Certificate = otherParams.Certificate;
            this.Credentials = otherParams.Credentials;
        }

        public void SetDefaults()
        {
            SetDefaults(DefaultPlatformType);
        }

        public virtual void SetDefaults(byte platformType)
        {
            PlatformType = platformType;
            ulong machineBase = 0;
            switch (platformType)
            {
                case XOn.XPLT_MOBILE:
                    machineBase = XOn.XboxId.MobileMachineBase;
                    ClientVersion = 1;
                    TitleID = 0x584D07D6;
                    TitleVersion = 0;
                    break;
                case XOn.XPLT_XBOX360:
                    machineBase = XOn.XboxId.XenonMachineBase;
                    ClientVersion = 8159;
                    TitleID = 0xFFFE07D1;
                    TitleVersion = 0xAAC4DC00;
                    break;
                case XOn.XPLT_PC:
                    machineBase = XOn.XboxId.PcMachineBase;
                    ClientVersion = 1;
                    TitleID = 0x4D530054;
                    TitleVersion = 0;
                    break;
                case XOn.XPLT_WEB:
                    machineBase = XOn.XboxId.XboxComMachineBase;
                    ClientVersion = 1;
                    TitleID = 0xDEADBEEF;
                    TitleVersion = 0;
                    break;
                default:
                    throw new ArgumentException("Invalid PlatformType: " + platformType);
            }
            MachineID = (machineBase + 1);

            Xuid = new UInt64[4];
            Gamertag = new String[4];
            Tier = new Byte?[4];
            Country = new Byte?[4];
            Privileges = new Byte[4][];

            NotBefore = DateTime.UtcNow;
            NotAfter = DateTime.UtcNow.AddMinutes(60);
            Audience = "http://liveconnect.xbox.com";
            AssertionID = String.Format("SamlSecurityToken-{0}", Guid.NewGuid().ToString());
            Issuer = "http://sts.xboxlive.com";
        }
    }

    public class GetSecurityTokenParameters : SamlTokenParameters
    {
        public GetSecurityTokenParameters(GetSecurityTokenParameters otherParams) : base(otherParams) { }
        public GetSecurityTokenParameters(byte platformType) : base(platformType) { }

        public override void SetDefaults(byte platformType)
        {
            base.SetDefaults(platformType);

            GenerateUserClaims = true;
            // TODO: OMG! Stupid SecurityTokens actually number users 1->4, so the default here should be 1 to make people happy. :(
            Xuid[0] = XOn.XboxId.UserBase + 1;
            Tier[0] = 6;
            Country[0] = 1;  // TODO: Change to US

            SubjectName = String.Format("0x{0:X16}", Xuid[0]);
        }
    }

    public class GetPartnerSecurityTicketParameters : SamlTokenParameters
    {
        public override void SetDefaults(byte platformType)
        {
            base.SetDefaults(platformType);

            SubjectName = XblSamlToken.subject_name_partner;
        }
    }

    /// <summary>
    /// Utility for cerating SAML Tokens of all types
    /// </summary>
    public static class SamlTokenUtil
    {
        /// <summary>
        /// Generate a SAML Token the same as the ones returned by GetSecurityToken
        /// </summary>
        /// <param name="param">The parameters for the SAML Token</param>
        /// <returns>A string containing the XML representation of the SAML Token</returns>
        /// <remarks>This just delegates directly to GenerateSamlTokenString</remarks>
        public static String GetSecurityToken(GetSecurityTokenParameters  param)
        {
            return GenerateSamlTokenString(param);
        }

        public static String GetParternSecurityTicket(GetPartnerSecurityTicketParameters param)
        {
            return GenerateSamlTokenString(param);
        }

        /// <summary>
        /// Generate a SAML Token based on the values in the SamlTokenParameters
        /// </summary>
        /// <param name="param">The parameters for the SAML Token</param>
        /// <returns>A string containing the XML representation of the SAML Token</returns>
        public static String GenerateSamlTokenString(SamlTokenParameters param)
        {
            // Create SAML conditions statement
            SamlConditions samlConditions = new SamlConditions(param.NotBefore, param.NotAfter);

            if(param.Audience != null)
            {
                SamlAudienceRestrictionCondition audienceRestriction = new SamlAudienceRestrictionCondition();
                audienceRestriction.Audiences.Add(new Uri(param.Audience));
                samlConditions.Conditions.Add(audienceRestriction);
            }

            // Create SAML attribute statement 
            SamlAttributeStatement samlAttributeStatement = new SamlAttributeStatement();

            // Add the subject
            GenerateSamlSubject(samlAttributeStatement, param);

            // Add the machine claims
            GenerateMachineClaims(samlAttributeStatement, param);

            // Add the user claims
            if (param.GenerateUserClaims)
            {

                for (int i = 0; i < 4; i++)
                {
                    if (param.Xuid[i] != 0)
                    {
                        GenerateUserClaims(samlAttributeStatement, param, i);
                    }
                }
            }

            // Then create the actual security tokne
            SamlSecurityToken samlToken = GenerateSamlToken(samlAttributeStatement, samlConditions, param);

            // And write it out to a string
            StringBuilder stringSamlToken = new StringBuilder();
            XmlWriter xWriter = XmlWriter.Create(stringSamlToken);
            WSSecurityTokenSerializer.DefaultInstance.WriteToken(xWriter, samlToken);

            return stringSamlToken.ToString();
        }

        /// <summary>
        /// Create a SamlSecurityToken with the attributes and conditions provided
        /// </summary>
        /// <param name="samlAttributeStatement">The SamlAttributes for the SAML Token</param>
        /// <param name="samlConditions">The SamlConditions for the SAML Token</param>
        /// <param name="param">Any additional parameters for the SAML Token</param>
        /// <returns>A new SamlSecurityToken</returns>
        private static SamlSecurityToken GenerateSamlToken(SamlAttributeStatement samlAttributeStatement, SamlConditions samlConditions, SamlTokenParameters param)
        {
            // Create the SAML statement Enumerable with one statement. 
            List<SamlStatement> samlStatements = new List<SamlStatement>();
            samlStatements.Add(samlAttributeStatement);

            SamlAssertion samlAssertion = new SamlAssertion(param.AssertionID, param.Issuer, param.NotBefore, samlConditions, null, samlStatements);

            samlAssertion.SigningCredentials = CreateSigningCredentials(param);

            // Create the SAML Token 
            SamlSecurityToken samlToken = new SamlSecurityToken(samlAssertion);

            return samlToken;
        }

        /// <summary>
        /// Create a set of SigningCredentials used to sign an SAML token
        /// </summary>
        /// <param name="param">The parameters for the credentials</param>
        /// <returns>A SigningCredentials object that can be used to sign a SAML token</returns>
        private static SigningCredentials CreateSigningCredentials(SamlTokenParameters param)
        {
            // The private key contained in the certificate will be used to sign the token.
            X509AsymmetricSecurityKey signingKey = new X509AsymmetricSecurityKey(param.Certificate);
            X509RawDataKeyIdentifierClause keyIdentifier = new X509RawDataKeyIdentifierClause(param.Certificate);

            // Signing credentials consist of private key in the certificate (see above), 
            // the signature algorithm, security algortihm and key identifier. 
            return new SigningCredentials(
                signingKey,
                SecurityAlgorithms.RsaSha1Signature,
                SecurityAlgorithms.Sha1Digest,
                new SecurityKeyIdentifier(keyIdentifier));
        }

        /// <summary>
        /// Add the subject information to the samlAttributeStatement
        /// </summary>
        /// <param name="samlAttributeStatement">The attribute statement to add the subject to</param>
        /// <param name="param">The parameters for the subject</param>
        private static void GenerateSamlSubject(SamlAttributeStatement samlAttributeStatement, SamlTokenParameters param)
        {
            samlAttributeStatement.SamlSubject = new SamlSubject(param.SubjectFormat, param.SubjectQualifier, param.SubjectName);
        }

        /// <summary>
        /// Add a set of of machine claims to the SMAL Attribute Statement
        /// </summary>
        /// <param name="samlAttributeStatement">The statement to add the claims to</param>
        /// <param name="param">The parameters for the claim</param>
        private static void GenerateMachineClaims(SamlAttributeStatement samlAttributeStatement, SamlTokenParameters param)
        {
            // PlatformType 
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_platformtype, XblSamlToken.ns_attribute_claims, param.PlatformType);

            // MachineID (will be 0 for platformType == XOn.XPLT_WEB_GAMES)
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_machineid, XblSamlToken.ns_attribute_claims, param.MachineID);

            // DeviceID
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_deviceid, XblSamlToken.ns_attribute_claims, param.DeviceID);

            // ClientVersion
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_clientversion, XblSamlToken.ns_attribute_claims, param.ClientVersion);

            // TitleID
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_titleid, XblSamlToken.ns_attribute_claims, param.TitleID);

            // TitleVersion
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_titleversion, XblSamlToken.ns_attribute_claims, param.TitleVersion);

            // Puid0
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_puid0, XblSamlToken.ns_attribute_claims, param.Puid0);

            // CID0
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_cid0, XblSamlToken.ns_attribute_claims, param.CID0);

            // PartnerID0
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_partnerid0, XblSamlToken.ns_attribute_claims, param.PartnerId0);

            // Gamertag0
            AddSamlAttribute(samlAttributeStatement, XblSamlToken.name_attribute_gamertag0, XblSamlToken.ns_attribute_claims, param.Gamertag0);
        }

        /// <summary>
        /// Add a set of user clams for a specific user to the SAML Attribute Statement
        /// </summary>
        /// <param name="samlAttributeStatement">The statement to add the claims to</param>
        /// <param name="param">The parameters for the claim</param>
        /// <param name="userIndex">The index of the user to add</param>
        private static void GenerateUserClaims(SamlAttributeStatement samlAttributeStatement, SamlTokenParameters param, Int32 userIndex)
        {
            // Xuid
            AddSamlAttribute(
                samlAttributeStatement,
                String.Format(XblSamlToken.name_attribute_xuid, userIndex),
                XblSamlToken.ns_attribute_claims,
                param.Xuid[userIndex]);

            // Gamertag
            AddSamlAttribute(
                samlAttributeStatement,
                String.Format(XblSamlToken.name_attribute_gamertag, userIndex),
                XblSamlToken.ns_attribute_claims,
                param.Gamertag[userIndex]);

            // Tier
            AddSamlAttribute(
                samlAttributeStatement,
                String.Format(XblSamlToken.name_attribute_tier, userIndex),
                XblSamlToken.ns_attribute_claims,
                param.Tier[userIndex]);

            // Country
            AddSamlAttribute(
                samlAttributeStatement,
                String.Format(XblSamlToken.name_attribute_country, userIndex),
                XblSamlToken.ns_attribute_claims,
                param.Country[userIndex]);

            // Privileges
            AddSamlAttribute(
                samlAttributeStatement,
                String.Format(XblSamlToken.name_attribute_privileges, userIndex),
                XblSamlToken.ns_attribute_claims,
                param.Privileges[userIndex]);
        }

        private static void AddSamlAttribute<T>(SamlAttributeStatement samlAttributeStatement, String attributeName, String attributeNamespace, Nullable<T> attributeValue)
            where T : struct
        {
            if (attributeValue.HasValue)
            {
                AddSamlAttribute(samlAttributeStatement, attributeName, attributeNamespace, attributeValue.Value);
            }
        }

        private static void AddSamlAttribute(SamlAttributeStatement samlAttributeStatement, String attributeName, String attributeNamespace, Object attributeValue)
        {
            if (attributeValue != null)
            {
                String attributeValueString = "";

                Array array = attributeValue as Array;
                if (array != null)
                {
                    if (array.Length > 0)
                    {
                        StringBuilder sb = new StringBuilder();
                        foreach (Object value in array)
                        {
                            sb.Append(value);
                            sb.Append(',');
                        }
                        sb.Remove(sb.Length - 1, 1);
                        attributeValue = sb.ToString();
                    }
                    else
                    {
                        attributeValue = "";
                    }
                }
                else
                {
                    try
                    {
                        attributeValueString = String.Format("0x{0:X}", attributeValue);
                    }
                    catch
                    {
                        // If we caught an exception, just get the ToString value
                        attributeValueString = attributeValue.ToString();
                    }

                }
                SamlAttribute samlAttribute = new SamlAttribute();
                samlAttribute.Name = attributeName;
                samlAttribute.Namespace = attributeNamespace;
                samlAttribute.AttributeValues.Add(attributeValueString);

                samlAttributeStatement.Attributes.Add(samlAttribute);
            }
        }
    }
}
