using System;
using System.Xml;

namespace ServerTestFramework.STFTools.ConfigFiles
{
    /// <summary>
    /// Wrapper for common operations on offer files.
    /// </summary>
    public class XmlOfferFile
    {
        private XmlDocument _offerXml;
        private XmlNamespaceManager _nsmgr;
        public enum platform{xbox1, xbox360};

		/// <summary>
		/// Create a representation of an xml offer file which can be accessed through
		/// XPATH calls.
		/// </summary>
		/// <param name="filename">File to open.</param>
		/// <param name="consoleType">Console type for this xml offer file.  Necessary because
		/// they use different namespaces.</param>
        public XmlOfferFile(string filename, platform consoleType)
        {
            _offerXml = new XmlDocument();
            _offerXml.Load(filename);
            _nsmgr = new XmlNamespaceManager(_offerXml.NameTable);
            if (consoleType == platform.xbox1) {
                _nsmgr.AddNamespace("xbo", "http://www.xboxlive.com/xboxoffer");
            } else if (consoleType == platform.xbox360) {
                _nsmgr.AddNamespace("xbo", "http://www.xboxlive.com/offer");                
            }
        }

		/// <summary>
		/// Returns the contentID of this offer.
		/// </summary>
        public string getContentId() 
        {
            XmlNode contentIdNode;
            XmlElement root = _offerXml.DocumentElement;
            contentIdNode=root.SelectSingleNode("xbo:content/xbo:contentID", _nsmgr);

            return contentIdNode.InnerXml.Substring(2);
        }

	        
		/// <summary>
		/// Returns a nodelist of nodes that match this xpath query.
		/// </summary>
		/// <param name="xpath">XPATH pointing to nodes to select.</param>
		/// <returns>XMLNodeList containing all nodes matched, or null if there are none.</returns>
		public XmlNodeList MultipleQuery(string xpath) {
            XmlNodeList ansList;
            XmlElement root = _offerXml.DocumentElement;
            ansList = root.SelectNodes(xpath, _nsmgr);
            if (ansList.Count == 0) {
                Global.RO.Warn("Warning:Multiple Xpath query has retrieved zero nodes.  Xpath query is:");
                Global.RO.Warn(xpath);
            }

            return ansList;
		}

		/// <summary>
		/// Returns the first XmlNode that matches the given XPATH.
		/// </summary>
		/// <param name="xpath">XPATH pointing to the node to select.</param>
		/// <returns>XmlNode of selected node, or null if there is no match.</returns>
        public XmlNode ArbitraryXpath(string xpath) {
            XmlNode contentIdNode;
            XmlElement root = _offerXml.DocumentElement;
            contentIdNode=root.SelectSingleNode(xpath, _nsmgr);
            if (contentIdNode == null) {
                Global.RO.Warn("Warning:Xpath query has retrieved zero nodes.  Xpath query is:");
                Global.RO.Warn(xpath);
            }
            return contentIdNode;
        }

        
		/// <summary>
		/// Takes a node already selected from this offer file, and selects from it again.  Required
		/// here because it needs the namespace manager.
		/// </summary>
		/// <param name="node">Node to select from.</param>
		/// <param name="xpath">XPATH to use relative to this node.</param>
		/// <returns>New XmlNode, relative from the given one.  Returns null if there is no match.</returns>
        public XmlNode RelativeXpath(XmlNode node, string xpath) {
            XmlNode ansNode = node.SelectSingleNode(xpath, _nsmgr);
            if (ansNode == null) {
                Global.RO.Warn("Warning:Relative Xpath query has retrieved zero nodes.  Xpath query is:");
                Global.RO.Warn(xpath);
            }
            return ansNode;
        }

    }
}
