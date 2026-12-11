//
// XmlUtil.cs
//
// Pretty-print XML documents into a formatted string
//

using System.IO;
using System.Runtime.InteropServices;
using System.Xml;

namespace STF.common.utilities2
{
    //
    // XmlPrettyPrint
    //

    [ComVisible(false)]
    public class XmlUtil
    {
        public static string PrettyPrint(string xml)
        {
            return PrettyPrint(xml, 4);
        }

        public static string PrettyPrint(string xml, int indentLevel)
        {
            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.LoadXml(xml);
            return PrettyPrint(xmlDoc, indentLevel);
        }

        public static string PrettyPrint(XmlDocument xmlDoc)
        {
            return PrettyPrint(xmlDoc, 4);
        }

        public static string PrettyPrint(XmlDocument xmlDoc, int indentLevel)
        {
            StringWriter sw = new StringWriter();

            XmlTextWriter xw = new XmlTextWriter(sw);
            xw.Namespaces = true;
            xw.Formatting = Formatting.Indented;
            xw.Indentation = indentLevel;
            xw.QuoteChar = '\'';
            xmlDoc.WriteTo(xw);
            xw.Close();

            // return the pretty-printed XML string
            return sw.ToString();
        }
    }
}

