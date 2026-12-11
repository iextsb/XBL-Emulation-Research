using System.Xml;

namespace ServerTestFramework.Utilities
{
    public class XmlUtil
    {
        #region SetChildNodeValue

        /// <summary>
        /// Sets a the value of a child node of a node.  If it does not exist it is created.
        /// </summary>
        public static void SetChildNodeValue(XmlNode parent, string name, string value)
        {
            XmlNode node=parent.SelectSingleNode(name);
            if (node==null)
            {
                node=parent.OwnerDocument.CreateNode(XmlNodeType.Element, name, "");
                parent.AppendChild(node);
            }
            node.InnerXml=value;
        }
        /// <summary>
        /// Sets a the value of a child node of a node.  If it does not exist it is created.
        /// </summary>
        public static void SetChildNodeValue(XmlNode parent, string name, int value)
        {
            SetChildNodeValue(parent, name, value.ToString());
        }
        /// <summary>
        /// Sets a the value of a child node of a node.  If it does not exist it is created.
        /// </summary>
        public static void SetChildNodeValue(XmlNode parent, string name, float value)
        {
            SetChildNodeValue(parent, name, value.ToString());
        }
        /// <summary>
        /// Sets a the value of a child node of a node.  If it does not exist it is created.
        /// </summary>
        public static void SetChildNodeValue(XmlNode parent, string name, bool value)
        {
            SetChildNodeValue(parent, name, value?"1":"0");
        }

        #endregion

        #region SetAttributeValue

        /// <summary>
        /// Sets an attribute value on a node.  If it does not exist it is created.
        /// </summary>
        /// <param name="node">The node to set on.</param>
        /// <param name="name">The name of the attribute to set.</param>
        /// <param name="val">The value to set.</param>
        public static void SetAttributeValue(XmlNode node, string name, string val)
        {
            XmlNode attr = node.Attributes.GetNamedItem(name);
            if (attr == null)
            {
                attr = node.OwnerDocument.CreateNode(XmlNodeType.Attribute, name, "");
                node.Attributes.SetNamedItem(attr);
            }
            attr.Value = val;
        }

        /// <summary>
        /// Sets an attribute value on a node.  If it does not exist it is created.
        /// </summary>
        /// <param name="node">The node to set on.</param>
        /// <param name="name">The name of the attribute to set.</param>
        /// <param name="val">The value to set.</param>
        public static void SetAttributeValue(XmlNode node, string name, int val)
        {
            SetAttributeValue(node, name, val.ToString());
        }

        /// <summary>
        /// Sets an attribute value on a node.  If it does not exist it is created.
        /// </summary>
        /// <param name="node">The node to set on.</param>
        /// <param name="name">The name of the attribute to set.</param>
        /// <param name="val">The value to set.</param>
        public static void SetAttributeValue(XmlNode node, string name, float val)
        {
            SetAttributeValue(node, name, val.ToString());
        }

        /// <summary>
        /// Sets an attribute value on a node.  If it does not exist it is created.
        /// </summary>
        /// <param name="node">The node to set on.</param>
        /// <param name="name">The name of the attribute to set.</param>
        /// <param name="val">The value to set.</param>
        public static void SetAttributeValue(XmlNode node, string name, bool val)
        {
            SetAttributeValue(node, name, (val ? "1" : "0"));
        }

        #endregion

        #region GetChildNodeValue

        /// <summary>
        /// Gets a the value of a child node of a node, or a default value if it does not exist.
        /// </summary>
        public static string GetChildNodeValue(XmlNode parent, string name, string defaultValue)
        {
            XmlNode node=parent.SelectSingleNode(name);
            if (node==null || node.InnerXml==null || node.InnerXml.Length==0)
            {
                return defaultValue;
            }
            return node.InnerXml;
        }

        /// <summary>
        /// Gets a the value of a child node of a node, or a default value if it does not exist.
        /// </summary>
        public static int GetChildNodeValue(XmlNode parent, string name, int defaultValue)
        {
            string ret=GetChildNodeValue(parent, name, defaultValue.ToString());
            return int.Parse(ret);
        }

        /// <summary>
        /// Gets a the value of a child node of a node, or a default value if it does not exist.
        /// </summary>
        public static long GetChildNodeValue(XmlNode parent, string name, long defaultValue)
        {
            string ret=GetChildNodeValue(parent, name, defaultValue.ToString());
            return long.Parse(ret);
        }

        /// <summary>
        /// Gets a the value of a child node of a node, or a default value if it does not exist.
        /// </summary>
        public static float GetChildNodeValue(XmlNode parent, string name, float defaultValue)
        {
            string ret=GetChildNodeValue(parent, name, defaultValue.ToString());
            return float.Parse(ret);
        }

        /// <summary>
        /// Gets a the value of a child node of a node, or a default value if it does not exist.
        /// </summary>
        public static bool GetChildNodeValue(XmlNode parent, string name, bool defaultValue)
        {
            int ret=GetChildNodeValue(parent, name, defaultValue?1:0);
            return ret!=0;
        }

        /// <summary>
        /// Gets the value of a child node of a node.
        /// Returns true if the value was found, false if it was not.
        /// </summary>
        public static bool GetChildNodeValue (XmlNode parent, string name, out bool result)
        {
            int ret = GetChildNodeValue(parent, name, 2);

            // default case
            if (ret == 2)
            {
                result = false;
                return false;
            }

            result = (ret != 0);
            return true;
        }

        #endregion

        #region GetAttributeValue

        /// <summary>
        /// Gets an attribute value on a node.  If it does not exist the default is returned.
        /// </summary>
        /// <param name="node">The node to get from.</param>
        /// <param name="name">The name of the attribute to get.</param>
        /// <param name="defaultValue">The default value to return if not found.</param>
        public static string GetAttributeValue(XmlNode node, string name, string defaultValue)
        {
            XmlNode attr = node.Attributes.GetNamedItem(name);
            if (attr == null || attr.Value == null)
            {
                return defaultValue;
            }
            return attr.Value;
        }

        /// <summary>
        /// Gets an attribute value on a node.  If it does not exist the default is returned.
        /// </summary>
        /// <param name="node">The node to get from.</param>
        /// <param name="name">The name of the attribute to get.</param>
        /// <param name="defaultValue">The default value to return if not found.</param>
        public static int GetAttributeValue(XmlNode node, string name, int defaultValue)
        {
            string get = GetAttributeValue(node, name, "");
            int val;
            if (get == "" || !int.TryParse(get, out val)) { return defaultValue; }
            return val;
        }

        /// <summary>
        /// Gets an attribute value on a node.  If it does not exist the default is returned.
        /// </summary>
        /// <param name="node">The node to get from.</param>
        /// <param name="name">The name of the attribute to get.</param>
        /// <param name="defaultValue">The default value to return if not found.</param>
        public static float GetAttributeValue(XmlNode node, string name, float defaultValue)
        {
            string get = GetAttributeValue(node, name, "");
            float val;
            if (get == "" || !float.TryParse(get, out val)) { return defaultValue; }
            return val;
        }

        /// <summary>
        /// Gets an attribute value on a node.  If it does not exist the default is returned.
        /// </summary>
        /// <param name="node">The node to get from.</param>
        /// <param name="name">The name of the attribute to get.</param>
        /// <param name="defaultValue">The default value to return if not found.</param>
        public static bool GetAttributeValue(XmlNode node, string name, bool defaultValue)
        {
            string get = GetAttributeValue(node, name, "");

            switch (get)
            {
                case "1": return true;
                case "0": return false;
                default: return defaultValue;
            }
        }

        #endregion

        #region GetGroupNode

        /// <summary>
        /// Retrieves the child node of a unique group node, or creates it if it does not exist.
        /// </summary>
        public static XmlNode GetGroupNode(XmlNode parent, string name)
        {
            XmlNode node=parent.SelectSingleNode(name);
            if (node==null)
            {
                node=parent.OwnerDocument.CreateNode(XmlNodeType.Element, name, "");
                parent.AppendChild(node);
            }
            return node;
        }

        /// <summary>
        /// Retrieves the child node of a unique group node, or creates it if it does not exist.
        /// </summary>
        public static XmlNode GetGroupNode(XmlDocument parent, string name)
        {
            XmlNode node=parent.SelectSingleNode(name);
            if (node==null)
            {
                node=parent.CreateNode(XmlNodeType.Element, name, "");
                parent.AppendChild(node);
            }
            return node;
        }

        #endregion
    }
}
