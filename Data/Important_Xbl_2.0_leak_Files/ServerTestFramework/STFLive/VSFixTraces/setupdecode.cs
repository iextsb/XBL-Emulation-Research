using System;
using System.Xml;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections;
using System.Reflection;

using STF.common.config;

namespace STF.common.config
{

    public class CSetupSecureResolver
    {
        public XmlDocument Doc
        {
            get
            {
                if (_doc == null)
                {
                    _doc = new XmlDocument();
                    _doc.Load(Path);
                }
                return _doc;
            }
        }

        public string Path
        {
            get
            {
                if (_path == null)
                {
                    _path = System.IO.Path.Combine(SetupUNC, "SITE.XML");
                }

                return _path;
            }
        }

        public String SetupUNC
        {
            get
            {
                if (_setupUNC == null)
                {
                    _setupUNC = Config.GetSetting(Setting.setup_secureUNC);
                }

                return _setupUNC;
            }
        }

        public string UserSecret(string identifier)
        {
            XmlNode node = Doc.DocumentElement.SelectSingleNode("//Site/Domain/Account[@Identifier = \"" + identifier + "\"]/Password");

            if (node == null)
            {
                throw new ApplicationException("ConfigDB specified account with identifier " + identifier + " that was not found in " + Path);
            }
            else
            {
                return node.InnerText;
            }
        }


        public string SSL_Secret(string identifier)
        {
            XmlNode node = Doc.DocumentElement.SelectSingleNode("//Site/Certificates/SSLCert[@Identifier = \"" + identifier + "\"]/Password");

            if (node == null)
            {
                throw new ApplicationException("ConfigDB specified an SSL Cert with identifier " + identifier + " that was not found in " + Path);
            }
            else
            {
                return node.InnerText;
            }
        }

        [Obsolete("Please use SSL_PFXFilePath(identifier) instead", false)]
        public string SSL_File(string identifier)
        {
            XmlNode node = Doc.DocumentElement.SelectSingleNode("//Site/Certificates/SSLCert[@Identifier = \"" + identifier + "\"]");
            
            if (node == null)
            {
                throw new ApplicationException("ConfigDB specified an SSL Cert with identifier " + identifier + " that was not found in " + Path);
            }
            else
            {
                return node.Attributes.GetNamedItem("File").Value;
            }         
        }

        public string SSL_PFXFilePath(string identifier)
        {
            XmlNode node = Doc.DocumentElement.SelectSingleNode("//Site/Certificates/SSLCert[@Identifier = \"" + identifier + "\"]");
            XmlNode node2 = node != null ? node.Attributes.GetNamedItem("File") : null;
            
            if (node == null || node2 == null)
            {
                throw new ApplicationException("ConfigDB specified an SSL Cert with identifier " + identifier + " that was not found in " + Path);
            }
            else
            {
                return GetFullPath(node2.Value);
            }         
        }

        [Obsolete("Please use SSL_CTLFilePath(identifier) instead", false)]
        public string SSL_CTLFile(string identifier)
        {
            XmlNode node = Doc.DocumentElement.SelectSingleNode("//Site/Certificates/SSLCert[@Identifier = \"" + identifier + "\"]");

            if (node == null)
            {
                throw new ApplicationException("ConfigDB specified an SSL Cert (CTL) with identifier " + identifier + " that was not found in " + Path);
            }
            else
            {
                return node.Attributes.GetNamedItem("CTLFile").Value;
            }
        }

        public string SSL_CTLFilePath(string identifier)
        {
            XmlNode node = Doc.DocumentElement.SelectSingleNode("//Site/Certificates/SSLCert[@Identifier = \"" + identifier + "\"]");
            XmlNode node2 = node != null ? node.Attributes.GetNamedItem("CTLFile") : null;

            if (node == null || node2 == null)
            {
                throw new ApplicationException("ConfigDB specified an SSL Cert (CTL) with identifier " + identifier + " that was not found in " + Path);
            }
            else
            {
                return GetFullPath(node2.Value);
            }
        }

        [Obsolete("Please use SSL_P7BFilePath(identifier) instead", false)]
        public string SSL_P7BFile(string identifier)
        {
            XmlNode node = Doc.DocumentElement.SelectSingleNode("//Site/Certificates/SSLCert[@Identifier = \"" + identifier + "\"]");

            if (node == null)
            {
                throw new ApplicationException("ConfigDB specified an SSL Cert (P7B) with identifier " + identifier + " that was not found in " + Path);
            }
            else
            {
                return node.Attributes.GetNamedItem("P7BFile").Value;
            }
        }

        public string SSL_P7BFilePath(string identifier)
        {
            XmlNode node = Doc.DocumentElement.SelectSingleNode("//Site/Certificates/SSLCert[@Identifier = \"" + identifier + "\"]");
            XmlNode node2 = node != null ? node.Attributes.GetNamedItem("P7BFile") : null;

            if (node == null || node2 == null)
            {
                throw new ApplicationException("ConfigDB specified an SSL Cert (P7B) with identifier " + identifier + " that was not found in " + Path);
            }
            else
            {
                return GetFullPath(node2.Value);
            }
        }

        private string GetFullPath(String filePath)
        {
            if (System.IO.Path.IsPathRooted(filePath))
            {
                return filePath;
            }
            else
            {
                return System.IO.Path.Combine(SetupUNC, filePath);
            }
        }

        private String _setupUNC = null;
        private XmlDocument _doc = null;
        private string _path = null;
    }
}
