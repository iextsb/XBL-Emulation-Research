using System;
using System.Xml;

namespace ServerTestFramework.Runner
{
    public class StfXmlDoc : XmlDocument
    {
        public StfXmlDoc() : base()
        {
        }

        public StfXmlDoc(string fileName) : base()
        {
            Load(fileName);
        }

        /// <summary>Path of the file identifier element.</summary>
        private const string FileIdentifierXPath = "/stf/configfile";

        /// <summary>Gets the named file identifier XmlNode from a document.</summary>
        private XmlNode GetFileIdentifier (XmlDocument doc, string identifier)
        {
            return doc.SelectSingleNode(FileIdentifierXPath + "[@identifier='" + identifier + "']");
        }

        /// <summary>
        /// Tests for the existence of a named file identifier element.
        /// </summary>
        /// <returns>True if the element exists; false otherwise.</returns>
        private bool TestForFileIdentifier (string identifier)
        {
            return (GetFileIdentifier(this, identifier) != null);
        }

        /// <summary>
        /// Conditionally merges the given document, based on whether it has been merged before or not.
        /// A known element is used to tag the merge.
        /// </summary>
        public void ConditionalMerge (XmlDocument doc, string pathToMerge, string identifier)
        {
            identifier = identifier.ToLower().Replace('\'', '_');

            if (!TestForFileIdentifier(identifier))
            {
                try
                {
                    Merge(doc, pathToMerge);
                }
                finally
                {
                    // make sure it got merged, if not, force it
                    if (!TestForFileIdentifier(identifier))
                    {
                        XmlNode stf = SelectSingleNode("stf");
                        XmlNode id = CreateElement("configfile");
                        XmlAttribute ident = CreateAttribute("identifier");
                        ident.Value = identifier;
                        id.Attributes.Append(ident);
                        stf.AppendChild(id);
                    }
                }
            }
        }

        public void Merge(XmlDocument doc, string pathToMerge)
        {
            XmlNode myRoot = SelectSingleNode(pathToMerge);
            if (myRoot == null)
            {
                AppendChild(ImportNode(doc.SelectSingleNode(pathToMerge), true));
            }
            else
            {
                XmlNode ssn = doc.SelectSingleNode(pathToMerge);

                if (ssn != null)
                {
                    foreach (XmlNode child in ssn.ChildNodes)
                    {
                        XmlNode localChild = ImportNode(child, true);
                        myRoot.AppendChild(localChild);
                    }
                }
            }
        }

        public XmlNode AddPath(string xpath)
        {
            xpath = xpath.TrimStart(new char[] {'/'});
            string[] pieces = xpath.Split(new char[] {'/'});
            string path = "/";
            XmlNode node = this;

            for (int i = 0; i < pieces.Length; i++)
            {
                path += "/" + pieces[i];
                XmlNode child = node.SelectSingleNode(path);
                if (child == null)
                {
                    child = this.CreateElement(pieces[i]);
                    node.AppendChild(child);
                }

                node = child;
            }

            return node;
        }

        public void SetParameter(string name, string value)
        {
            //see if the node already exists, make if not
            XmlNode paramNode=SelectSingleNode("/stf/config/parameters/parameter[@name='" + name + "']");
            if (paramNode==null)
            {
                XmlNode paramsNode = AddPath("/stf/config/parameters");
                paramNode = CreateElement("parameter");
                paramsNode.AppendChild(paramNode);
            }

            //set value
            XmlAttribute attr;
            attr = CreateAttribute("name");
            attr.Value = name;
            paramNode.Attributes.Remove(paramNode.Attributes["name"]);
            paramNode.Attributes.Append(attr);

            attr = CreateAttribute("value");
            attr.Value = value;
            paramNode.Attributes.Remove(paramNode.Attributes["value"]);
            paramNode.Attributes.Append(attr);
        }

        public void SetBoolParameter(string name, bool value)
        {
            SetParameter(name, value ? "true" : "false");
        }

        public string GetParameter(string name)
        {
            XmlNode paramNode = SelectSingleNode("/stf/config/parameters/parameter[@name='" + name + "']");
            if (paramNode == null || paramNode.Attributes["value"] == null)
                return null;
            return paramNode.Attributes["value"].Value;
        }

        public bool GetBoolParameter(string name)
        {
            string v = GetParameter(name);
            return v == "true" ? true : false;
        }


    }

    public class StfXmlDocException : Exception
    {
        public StfXmlDocException (string message) : base(message) { }
    }
}
