using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

/// <summary>
/// Utility class for serializing and deserializing various configuration files.
/// </summary>
public static class ConfigFileSerializer
{
    public static object FromXml(Type configFileType, string configFilePath)
    {
        if (null == configFilePath)
        {
            throw new ArgumentNullException("configFilePath");
        }

        if (!File.Exists(configFilePath))
        {
            return null;
        }

        object configObj = null;
        StreamReader reader = null;
        using (reader = new StreamReader(configFilePath))
        {
            XmlTextReader xmlReader = null;
            XmlSerializer serializer = null;
            using (xmlReader = new XmlTextReader(reader))
            {
                serializer = new XmlSerializer(configFileType);
                configObj = serializer.Deserialize(xmlReader);
            }
        }

        return configObj;
    }

    public static void ToXml(string configFilePath, object configObject)
    {
        if (null == configFilePath)
        {
            throw new ArgumentNullException("configFilePath");
        }

        if (configObject == null)
            return;

        /*
         * We need to go through the pain of creating an XmlDocument from
         * the serialized XML stream so that when we can duplicate the
         * format of the config file when it's saved from the tools.
         */
        XmlDocument doc = new XmlDocument();
        using (XmlTextWriter xtw = new XmlTextWriter(configFilePath, System.Text.Encoding.Unicode))
        {
            xtw.Formatting = Formatting.Indented;
            xtw.Indentation = 2;
            xtw.IndentChar = ' ';

            XmlSerializer serializer = new XmlSerializer(configObject.GetType());
            using (StringWriter sw = new StringWriter())
            {
                serializer.Serialize(sw, configObject);
                doc.LoadXml(sw.ToString());
                doc.Save(xtw);
            }
        }
    }
}
