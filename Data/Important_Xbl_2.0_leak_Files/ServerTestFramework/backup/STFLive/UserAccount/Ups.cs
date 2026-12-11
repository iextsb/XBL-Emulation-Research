using System;
using System.Xml;

namespace ServerTestFramework.LiveService.UserAccount
{
    /// <summary>
    /// Summary description for Ups.
    /// </summary>
    // Utility class to read and write to the Ups profile xml blob

    public class UpsProfile
    {
        public enum ProfileAttribute
        {
            FirstName,
            LastName,
            BirthDate,
            Street1,
            Street2,
            City,
            County,
            Country,
            Region,
            PostalCode,
            Phone,
            Email,
            Gamertag
        }

        private string m_firstName;
        private string m_lastName;
        private DateTime m_birthDate;
        private string m_street1;
        private string m_street2;
        private string m_city;
        private string m_country;
        private string m_county;
        private string m_region;
        private string m_postalCode;
        private string m_phonePrefix;
        private string m_phoneNumber;
        private string m_phoneExtension;
        private string m_email;
        private string m_gamertag;

        private int m_valueSet;
        
        public UpsProfile()
        {
            m_valueSet = 0;
        }

        public UpsProfile(string profileXml)
        {
            UpsProfileXml xml = new UpsProfileXml(profileXml);
            
            //        "Personal2_CS.Name_First",
            //        "Personal2_CS.Name_Last",
            //        "Personal_CS.Birthdate",
            //        "Addresses_CS.Home_Street1",
            //        "Addresses_CS.Home_Street2",
            //        "Addresses_CS.Home_City",
            //        "Addresses_CS.Home_County",
            //        "Addresses_CS.Home_Country",
            //        "Addresses_CS.Home_Region",
            //        "Addresses_CS.Home_PostalCode",
            //        "xbox.dayphone"
            //      "xbox.email"
            //      "xbox.gamertag"
            
            string s = "";
            if (xml.IsAttributeInString("Personal2_CS", "Name_First"))       xml.GetAttributeString("Personal2_CS", "Name_First", out m_firstName);
            if (xml.IsAttributeInString("Personal2_CS", "Name_Last"))        xml.GetAttributeString("Personal2_CS", "Name_Last", out m_lastName);

            if (xml.IsAttributeInString("Personal_CS", "Birthdate"))
            {
                xml.GetAttributeString("Personal_CS", "Birthdate", out s);
                if(s != "")
                    m_birthDate = DateTime.Parse(s.Replace(":", "/"));
            }
            
            if (xml.IsAttributeInString("Addresses_CS", "Home_Street1"))     xml.GetAttributeString("Addresses_CS", "Home_Street1", out m_street1);
            if (xml.IsAttributeInString("Addresses_CS", "Home_Street2"))     xml.GetAttributeString("Addresses_CS", "Home_Street2", out m_street2);
            if (xml.IsAttributeInString("Addresses_CS", "Home_City"))        xml.GetAttributeString("Addresses_CS", "Home_City", out m_city);
            if (xml.IsAttributeInString("Addresses_CS", "Home_County"))      xml.GetAttributeString("Addresses_CS", "Home_County", out m_county);
            if (xml.IsAttributeInString("Addresses_CS", "Home_Country"))      xml.GetAttributeString("Addresses_CS", "Home_Country", out m_country);          
            if (xml.IsAttributeInString("Addresses_CS", "Home_Region"))      xml.GetAttributeString("Addresses_CS", "Home_Region", out m_region);
            if (xml.IsAttributeInString("Addresses_CS", "Home_PostalCode"))  xml.GetAttributeString("Addresses_CS", "Home_PostalCode", out m_postalCode);

            if (xml.IsAttributeInString("xbox", "dayphone"))
            {
                xml.GetAttributeString("xbox", "dayphone", out s);
                int start = (s.IndexOf(')') == -1) ? -1 : s.IndexOf(')');
                int end = (s.IndexOf('x') == -1) ? s.Length : s.IndexOf('x');
                if (start != -1)
                {
                    m_phonePrefix = s.Substring(s.IndexOf('(') + 1, s.IndexOf(')') - s.IndexOf('('));
                    m_phonePrefix = m_phonePrefix.Trim();
                }
                m_phoneNumber = s.Substring(start + 1, end - start - 1);
                m_phoneNumber = m_phoneNumber.Trim();
                if (s.IndexOf('x') != -1)
                {
                    m_phoneExtension = s.Substring(end + 1);
                    m_phoneExtension = m_phoneExtension.Trim();
                }
            }
            if (xml.IsAttributeInString("xbox", "email"))                    xml.GetAttributeString("xbox", "email", out m_email);
            if (xml.IsAttributeInString("xbox", "gamertag")) xml.GetAttributeString("xbox", "gamertag", out m_gamertag);

            m_valueSet = 0;
        }

        
        public string FirstName 
        { 
            get { return m_firstName; } 
            set 
            { 
                m_firstName = value; 
                m_valueSet |= 0x0001;
            }
        }
        public string LastName 
        { 
            get { return m_lastName; } 
            set 
            { 
                m_lastName = value; 
                m_valueSet |= 0x0002;
            }
        }
        public DateTime BirthDate 
        { 
            get { return m_birthDate; } 
            set 
            { 
                m_birthDate = value; 
                m_valueSet |= 0x0004;
            }
        }
        public string Street1 
        { 
            get { return m_street1; } 
            set 
            { 
                m_street1 = value; 
                m_valueSet |= 0x0008;
            }
        }
        public string Street2 
        { 
            get { return m_street2; } 
            set 
            { 
                m_street2 = value; 
                m_valueSet |= 0x0010;
            }
        }
        public string City 
        { 
            get { return m_city; } 
            set 
            { 
                m_city = value; 
                m_valueSet |= 0x0020;
            }
        }
        public string Country 
        { 
            get { return m_country; } 
            set 
            { 
                m_country = value; 
                m_valueSet |= 0x0040;
            }
        }
        public string County 
        { 
            get { return m_county; } 
            set 
            { 
                m_county = value; 
                m_valueSet |= 0x0080;
            }
        }
        public string Region 
        { 
            get { return m_region; } 
            set 
            { 
                m_region = value; 
                m_valueSet |= 0x0100;
            }
        }
        public string PostalCode 
        { 
            get { return m_postalCode; } 
            set 
            { 
                m_postalCode = value; 
                m_valueSet |= 0x0200;
            }
        }
        public string PhonePrefix 
        { 
            get { return m_phonePrefix; } 
            set 
            { 
                m_phonePrefix = value; 
                m_valueSet |= 0x0400;   // one bit for all phone data
            }
        }
        public string PhoneNumber 
        { 
            get { return m_phoneNumber; } 
            set 
            { 
                m_phoneNumber = value; 
                m_valueSet |= 0x0400;   // one bit for all phone data
            }
        }
        public string PhoneExtension 
        { 
            get { return m_phoneExtension; } 
            set 
            { 
                m_phoneExtension = value; 
                m_valueSet |= 0x0400;   // one bit for all phone data
            }
        }
        public string Email 
        { 
            get { return m_email; } 
            set 
            { 
                m_email = value; 
                m_valueSet |= 0x0800;
            }
        }
        public string Gamertag
        {
            get { return m_gamertag; }
            set
            {
                m_gamertag = value;
                m_valueSet |= 0x1000;
            }
        }

        public void UpdateUpsProfile(ulong passportPuid)
        {
            UpdateUpsProfile(passportPuid, null);
        }


        public void UpdateUpsProfile(ulong passportPuid, string altUpsUrl)
        {
            string birthDateString = String.Format("{0:d2}:{1:d2}:{2:d4}", m_birthDate.Day, m_birthDate.Month, m_birthDate.Year);
            string phoneString = "";
            if (m_phonePrefix != null) phoneString += String.Format("({0}) ", m_phonePrefix);
            if (m_phoneNumber != null) phoneString += m_phoneNumber;
            if (m_phoneExtension != null) phoneString += String.Format(" x{0}", m_phoneExtension);
    
            UpsProfileXml profileXml = new UpsProfileXml(passportPuid);
            if ((m_valueSet & 0x0001) == 0x0001) profileXml.AppendAttributeString(ProfileAttribute.FirstName,  m_firstName);
            if ((m_valueSet & 0x0002) == 0x0002) profileXml.AppendAttributeString(ProfileAttribute.LastName,   m_lastName);
            if ((m_valueSet & 0x0004) == 0x0004) profileXml.AppendAttributeString(ProfileAttribute.BirthDate,  birthDateString);
            if ((m_valueSet & 0x0008) == 0x0008) profileXml.AppendAttributeString(ProfileAttribute.Street1,    m_street1);
            if ((m_valueSet & 0x0010) == 0x0010) profileXml.AppendAttributeString(ProfileAttribute.Street2,    m_street2);
            if ((m_valueSet & 0x0020) == 0x0020) profileXml.AppendAttributeString(ProfileAttribute.City,       m_city);
            if ((m_valueSet & 0x0040) == 0x0040) profileXml.AppendAttributeString(ProfileAttribute.Country,    m_country);
            if ((m_valueSet & 0x0080) == 0x0080) profileXml.AppendAttributeString(ProfileAttribute.County,     m_county);
            if ((m_valueSet & 0x0100) == 0x0100) profileXml.AppendAttributeString(ProfileAttribute.Region,     m_region);
            if ((m_valueSet & 0x0200) == 0x0200) profileXml.AppendAttributeString(ProfileAttribute.PostalCode, m_postalCode);
            if ((m_valueSet & 0x0400) == 0x0400) profileXml.AppendAttributeString(ProfileAttribute.Phone,      phoneString);
            if ((m_valueSet & 0x0800) == 0x0800) profileXml.AppendAttributeString(ProfileAttribute.Email,      m_email);
            if ((m_valueSet & 0x1000) == 0x1000) profileXml.AppendAttributeString(ProfileAttribute.Gamertag, m_gamertag);

            // send the profile string via the update profile XRL
            XRLXeUpsUpdateProfile updateProfileRequest = new XRLXeUpsUpdateProfile();
            updateProfileRequest.Profile = profileXml.Xml;
            if(altUpsUrl != null)
                updateProfileRequest.CustomHeader = altUpsUrl;
                
            if (!updateProfileRequest.Execute()) throw new Exception("XRLXeUpsUpdateProfile.Execute failed: " + updateProfileRequest.GetDumpString());

            m_valueSet = 0;  // reset which items have changed.
        }

        public string ReturnUpsProfileXML(ulong passportPuid)
        {
            string birthDateString = String.Format("{0:d2}:{1:d2}:{2:d4}", m_birthDate.Day, m_birthDate.Month, m_birthDate.Year);
            string phoneString = "";
            if (m_phonePrefix != null) phoneString += String.Format("({0}) ", m_phonePrefix);
            if (m_phoneNumber != null) phoneString += m_phoneNumber;
            if (m_phoneExtension != null) phoneString += String.Format(" x{0}", m_phoneExtension);

            UpsProfileXml profileXml = new UpsProfileXml(passportPuid);
            if ((m_valueSet & 0x0001) == 0x0001) profileXml.AppendAttributeString(ProfileAttribute.FirstName,  m_firstName);
            if ((m_valueSet & 0x0002) == 0x0002) profileXml.AppendAttributeString(ProfileAttribute.LastName,   m_lastName);
            if ((m_valueSet & 0x0004) == 0x0004) profileXml.AppendAttributeString(ProfileAttribute.BirthDate,  birthDateString);
            if ((m_valueSet & 0x0008) == 0x0008) profileXml.AppendAttributeString(ProfileAttribute.Street1,    m_street1);
            if ((m_valueSet & 0x0010) == 0x0010) profileXml.AppendAttributeString(ProfileAttribute.Street2,    m_street2);
            if ((m_valueSet & 0x0020) == 0x0020) profileXml.AppendAttributeString(ProfileAttribute.City,       m_city);
            if ((m_valueSet & 0x0040) == 0x0040) profileXml.AppendAttributeString(ProfileAttribute.Country,    m_country);
            if ((m_valueSet & 0x0080) == 0x0080) profileXml.AppendAttributeString(ProfileAttribute.County,     m_county);
            if ((m_valueSet & 0x0100) == 0x0100) profileXml.AppendAttributeString(ProfileAttribute.Region,     m_region);
            if ((m_valueSet & 0x0200) == 0x0200) profileXml.AppendAttributeString(ProfileAttribute.PostalCode, m_postalCode);
            if ((m_valueSet & 0x0400) == 0x0400) profileXml.AppendAttributeString(ProfileAttribute.Phone,      phoneString);
            if ((m_valueSet & 0x0800) == 0x0800) profileXml.AppendAttributeString(ProfileAttribute.Email,      m_email);
            if ((m_valueSet & 0x1000) == 0x1000) profileXml.AppendAttributeString(ProfileAttribute.Gamertag, m_gamertag);

            return profileXml.Xml;
        }

        protected class UpsProfileXml
        {
            public UpsProfileXml(string profileXml)
            {
                Init(profileXml);
            }
        
            public UpsProfileXml(ulong puid)
            {
                Init(puid);
            }
        
            public string Xml
            {
                get 
                { 
                    return _xml.OuterXml; 
                }
            }
        
            protected void Init(string profileXml)
            {
                // Load xml document
                _xml = new XmlDocument();
                _xml.LoadXml(profileXml);
            
                // Load namespaces
                _nsm = new XmlNamespaceManager(_xml.NameTable);
                _nsm.AddNamespace("p", _passportUserNs);
            
                // Get the userData element node
                _userDataNode = _xml.SelectSingleNode("/p:userData", _nsm);
                if(_userDataNode == null)
                    throw new Exception("Cannot find 'userData' element in profile xml");
            }
        
            protected void Init(ulong puid)
            {
                _xml = new XmlDocument();
                _nsm = new XmlNamespaceManager(_xml.NameTable);
                _nsm.AddNamespace("p", _passportUserNs);
            
                // Create an empty profile xml
                _userDataNode = _xml.CreateElement("p:userData", _passportUserNs);
                _xml.AppendChild(_userDataNode);
                XmlNode dataOwnerNode = _xml.CreateElement("p:dataOwner", _passportUserNs);
                dataOwnerNode.InnerText = puid.ToString("X016");
                _userDataNode.AppendChild(dataOwnerNode);
            }
        
            public ulong GetPassportPuid()
            {
                XmlNode node;

                if((node = _xml.SelectSingleNode("/p:userData/p:dataOwner", _nsm)) == null)
                    throw new Exception("Cannot find passport-puid in profile xml");
                
                return Convert.ToUInt64(node.InnerText, 16);
            }
        
            protected XmlNode GetAttributeNode(string namespc, string attributeName)
            {
                XmlNode node;
            
                namespc       = namespc.ToUpper();
                attributeName = attributeName.ToUpper();
            
                node = _xml.SelectSingleNode(
                    string.Format("/p:userData/p:propertyCollection[@name=\"{0}\"]/p:property[@name=\"{1}\"]", 
                    namespc, attributeName), _nsm);
                
                if(node == null)
                    throw new Exception(string.Format("Cannot find attribute {0}.{1} in profile xml:\n", namespc, attributeName));
                
                return node;
            }
        
            public bool IsAttributeInString (string namespc, string attributeName)
            {
                XmlNode node;
                try
                {
                    node = GetAttributeNode(namespc, attributeName);
                }
                catch (Exception)
                {
                    return false;
                }
            
                string attributeType = node.Attributes["datatype"].Value.ToLower();

                return (attributeType == "nil" || attributeType == "string" || attributeType == "bstr");
            }

            public bool GetAttributeString(
                string namespc, 
                string attributeName,
                out string value
                )
            {
                XmlNode node = GetAttributeNode(namespc, attributeName);
            
                string attributeType = node.Attributes["datatype"].Value.ToLower();

                if(attributeType == "nil")
                {
                    value  = string.Empty;
                    return false;
                }
                else if(attributeType == "string" || attributeType == "bstr")
                {
                    value = node.InnerText;
                    return true;
                }
                else
                {
                    throw new Exception(string.Format("Attribute {0}.{1} is not string. Profile xml:", namespc, attributeName));
                }
            }
        

            // possible attributes:
            //        "Personal2_CS.Name_First",
            //        "Personal2_CS.Name_Last",
            //        "Personal_CS.Birthdate",
            //        "Addresses_CS.Home_Street1",
            //        "Addresses_CS.Home_Street2",
            //        "Addresses_CS.Home_City",
            //        "Addresses_CS.Home_County",
            //        "Addresses_CS.Home_Country",
            //        "Addresses_CS.Home_Region",
            //        "Addresses_CS.Home_PostalCode",
            //        "xbox.dayphone"
            //      "xbox.email"
            //      "xbox.gamertag"
            protected void AppendAttribute(ProfileAttribute profileAttribute, string datatype, string value)
            {
                string namespc = "";
                string attributeName = "";

                switch (profileAttribute)
                {
                    case ProfileAttribute.FirstName : 
                        namespc = "Personal2_CS"; attributeName = "Name.First";
                        break;
                    case ProfileAttribute.LastName : 
                        namespc = "Personal2_CS"; attributeName = "Name.Last";
                        break;
                    case ProfileAttribute.BirthDate : 
                        namespc = "Personal_CS"; attributeName = "Birthdate";
                        break;
                    case ProfileAttribute.Street1 : 
                        namespc = "Addresses_CS"; attributeName = "Home.Street1";
                        break;
                    case ProfileAttribute.Street2 : 
                        namespc = "Addresses_CS"; attributeName = "Home.Street2";
                        break;
                    case ProfileAttribute.City : 
                        namespc = "Addresses_CS"; attributeName = "Home.City";
                        break;
                    case ProfileAttribute.County : 
                        namespc = "Addresses_CS"; attributeName = "Home.County";
                        break;
                    case ProfileAttribute.Country : 
                        namespc = "Addresses_CS"; attributeName = "Home.Country";
                        break;
                    case ProfileAttribute.Region : 
                        namespc = "Addresses_CS"; attributeName = "Home.Region";
                        break;
                    case ProfileAttribute.PostalCode : 
                        namespc = "Addresses_CS"; attributeName = "Home.PostalCode";
                        break;
                    case ProfileAttribute.Phone : 
                        namespc = "xbox"; attributeName = "dayphone";
                        break;
                    case ProfileAttribute.Email : 
                        namespc = "xbox"; attributeName = "email";
                        break;
                    case ProfileAttribute.Gamertag:
                        namespc = "xbox"; attributeName = "gamertag";
                        break;
                    default:
                        throw new Exception("Invalid values for ProfileAttribute");
                }
                XmlNode attributeNode;
                XmlNode namespcNode;
                XmlAttribute attribute;
            
                namespc       = namespc.ToUpper();
                attributeName = attributeName.ToUpper();
                datatype      = datatype.ToLower();
            
                namespcNode = _xml.SelectSingleNode(
                    string.Format("/p:userData/p:propertyCollection[@name=\"{0}\"]", namespc), _nsm);
                
                if(namespcNode == null)
                {
                    namespcNode = _xml.CreateElement("p:propertyCollection", _passportUserNs);
                    attribute = _xml.CreateAttribute("name");
                    attribute.Value = namespc;
                    namespcNode.Attributes.Append(attribute);
                    _userDataNode.AppendChild(namespcNode);
                }
            
                attributeNode = namespcNode.SelectSingleNode(
                    string.Format("p:property[@name=\"{0}\"]", attributeName), _nsm);
                
                if(attributeNode == null)
                {
                    attributeNode = _xml.CreateElement("p:property", _passportUserNs);
                    namespcNode.AppendChild(attributeNode);
                }
            
                attribute = _xml.CreateAttribute("name");
                attribute.Value = attributeName;
                attributeNode.Attributes.Append(attribute);
            
                attribute = _xml.CreateAttribute("datatype");
                attribute.Value = datatype;
                attributeNode.Attributes.Append(attribute);

                attributeNode.InnerText = value;
            }
        
            public void AppendAttributeString(ProfileAttribute attribute, string value)
            {
                if(value == null)
                    AppendAttribute(attribute, "nil", string.Empty);
                else
                    AppendAttribute(attribute, "string", value);
            }
        
            protected static string _passportUserNs = "http://schemas.microsoft.com/Passport/User";
            protected XmlDocument _xml;
            protected XmlNamespaceManager _nsm;
            protected XmlNode _userDataNode;
        }


        public static byte CountryIdFromCountryCode(string code)
        {
            string[] countryCodes = {
                                        "AE", "AL", "AM", "AR", "AT", "AU", "AZ", "BE", "BG", "BH",
                                        "BN", "BO", "BR", "BY", "BZ", "CA", "CB", "CH", "CL", "CN",
                                        "CO", "CR", "CZ", "DE", "DK", "DO", "DZ", "EC", "EE", "EG",
                                        "ES", "FI", "FO", "FR", "GB", "GE", "GR", "GT", "HK", "HN",
                                        "HR", "HU", "ID", "IE", "IL", "IN", "IQ", "IR", "IS", "IT",
                                        "JM", "JO", "JP", "KE", "KG", "KR", "KW", "KZ", "LB", "LI",
                                        "LT", "LU", "LV", "LY", "MA", "MC", "MK", "MN", "MO", "MV",
                                        "MX", "MY", "NI", "NL", "NO", "NZ", "OM", "PA", "PE", "PH",
                                        "PK", "PL", "PR", "PT", "PY", "QA", "RO", "RU", "SA", "SE",
                                        "SG", "SI", "SK", "SP", "SV", "SY", "TH", "TN", "TR", "TT",
                                        "TW", "UA", "US", "UY", "UZ", "VE", "VN", "YE", "ZA", "ZW"
                                    };

            byte i=0;
            while (countryCodes[i] != code.ToUpper()) i++;

            if (countryCodes[i] == code.ToUpper())
                return (byte)(i+1); // countryIds start at 1, not 0
            else 
                return 0;
        }

        public static string CountryCodeFromCountryId(byte countryId)
        {
            string[] countryCodes = {
                                        "AE", "AL", "AM", "AR", "AT", "AU", "AZ", "BE", "BG", "BH",
                                        "BN", "BO", "BR", "BY", "BZ", "CA", "CB", "CH", "CL", "CN",
                                        "CO", "CR", "CZ", "DE", "DK", "DO", "DZ", "EC", "EE", "EG",
                                        "ES", "FI", "FO", "FR", "GB", "GE", "GR", "GT", "HK", "HN",
                                        "HR", "HU", "ID", "IE", "IL", "IN", "IQ", "IR", "IS", "IT",
                                        "JM", "JO", "JP", "KE", "KG", "KR", "KW", "KZ", "LB", "LI",
                                        "LT", "LU", "LV", "LY", "MA", "MC", "MK", "MN", "MO", "MV",
                                        "MX", "MY", "NI", "NL", "NO", "NZ", "OM", "PA", "PE", "PH",
                                        "PK", "PL", "PR", "PT", "PY", "QA", "RO", "RU", "SA", "SE",
                                        "SG", "SI", "SK", "SP", "SV", "SY", "TH", "TN", "TR", "TT",
                                        "TW", "UA", "US", "UY", "UZ", "VE", "VN", "YE", "ZA", "ZW"
                                    };

            if (countryId > 0 && countryId <= countryCodes.Length)
                return countryCodes[countryId-1]; // countryIds start at 1, not 0
            else
                return "";
        }
    }

    public static class UpsUtilities
    {
        public static bool XeUpsGetProfile_VeirfyGamertag(ulong passportUserPuid, string gamertag)
        {
            // update the xbox namespace
            XRLXeUpsGetProfile request = new XRLXeUpsGetProfile();
            XRLXeUpsGetProfileResponse response = new XRLXeUpsGetProfileResponse();
            request.Puid = passportUserPuid;
            request.Attributes = string.Join(",", new string[] {
                    "xbox.dayphone",
                    "xbox.email",
                    "xbox.gamertag"});

            // send the request
            if (!request.Execute(out response)) throw new UnexpectedTestResultException(request.GetDumpString());
            if (request.XErr != HResult.S_OK) throw new UnexpectedTestResultException(request.GetDumpString());

            Global.RO.Success(response.Profile);
            UpsProfile xboxProfile = new UpsProfile(response.Profile);

            return (gamertag == xboxProfile.Gamertag);
        }
    }
}
