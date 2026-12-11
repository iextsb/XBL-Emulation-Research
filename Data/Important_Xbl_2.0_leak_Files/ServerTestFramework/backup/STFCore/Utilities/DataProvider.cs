using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
//using System.Runtime.Serialization;

namespace ServerTestFramework.Utilities
{
    public abstract class DataProvider
    {
        private Dictionary<string, string> m_dictValues = new Dictionary<string, string>();
        private Dictionary<string, WeightedValues> m_dictWeightedValues = new Dictionary<string, WeightedValues>();

        protected DataProvider(string xmlFileName)
        {
            // Open XML file
            XmlDocument doc = new XmlDocument();
            doc.Load(xmlFileName);

            // Insert each key/value pair into dictionary
            XmlNode root = doc.DocumentElement;

            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.Name == "KVPair")
                {
                    string key = GetAttrValue(node, "key");
                    System.Diagnostics.Debug.WriteLine("key == " + key);
                    //string value = GetAttrValue(node, "value");
                    string value = node.InnerXml;
                    System.Diagnostics.Debug.WriteLine("value == " + value);
                    m_dictValues.Add(key, value);
                }

                if (node.Name == "WeightedValues")
                {
                    WeightedValues wvalues = WeightedValues.LoadFromXml(node);
                    System.Diagnostics.Debug.WriteLine("wvalues.key == " + wvalues.key);
                    m_dictWeightedValues.Add(wvalues.key, wvalues);
                }
            }
        }

        private string GetAttrValue(XmlNode node, string name)
        {
            XmlNode attr = node.Attributes.GetNamedItem(name);
            if (attr == null || attr.Value == null)
            {
                throw new Exception("DataProvider::GetAttrValue: attribute value may not be null");
            }
            return attr.Value;
        }

        protected string GetSingleValue(string key)
        {
            return m_dictValues[key];
        }

        protected object GetWeightedValue(string key)
        {
            return m_dictWeightedValues[key].GetWeightedValue();
        }

        // XML Serializing a Hashtable or generic Dictionary (from petes, CLR dev)
        public static void Serialize(TextWriter writer, IDictionary dictionary)
        {
            List<Entry> entries = new List<Entry>(dictionary.Count);
            foreach (object key in dictionary.Keys)
            {
                entries.Add(new Entry(key, dictionary[key]));
            }

            XmlSerializer serializer = new XmlSerializer(typeof(List<Entry>));
            serializer.Serialize(writer, entries);
        }

        public static void Deserialize(TextReader reader, IDictionary dictionary)
        {
            dictionary.Clear();
            XmlSerializer serializer = new XmlSerializer(typeof(List<Entry>));
            List<Entry> list = (List<Entry>)serializer.Deserialize(reader);

            foreach (Entry entry in list)
            {
                dictionary[entry.Key] = entry.Value;
            }
        }

        public class Entry
        {
            public object Key;
            public object Value;

            public Entry()
            {
            }

            public Entry(object key, object value)
            {
                Key = key;
                Value = value;
            }
        }
    }

    [XmlRoot("WeightedValues")]
    public class WeightedValues
    {
        public struct WeightedValue
        {
            public object Value;
            public float Weight;

            public WeightedValue(object value, float weight)
            {
                Value = value;
                Weight = weight;
            }
        }

        [XmlElement("key")]
        public string key = null;
        [XmlElement("WeightedValue")]
        public List<WeightedValue> dictWeightedValues = new List<WeightedValue>();
        [XmlElement("totalWeight")]
        public float totalWeight = 0;

        public WeightedValues()
        {
        }

        public WeightedValues(string key)
        {
            this.key = key;
        }

        static public WeightedValues LoadFromXml(XmlNode xmlNode)
        {
            StringReader reader = new StringReader(xmlNode.OuterXml);
            
            // Read it back out as Xml
            System.Xml.Serialization.XmlSerializer ser = new XmlSerializer(typeof(WeightedValues));
            return (WeightedValues)ser.Deserialize(reader);
        }

        public string ToXml()
        {
            // Write the Xml out to a memory stream
            System.Xml.Serialization.XmlSerializer ser = new XmlSerializer(typeof(WeightedValues));
            StringWriter writer = new StringWriter();

            // Remove empty xsd/xsi attribs from output
            XmlSerializerNamespaces xsn = new XmlSerializerNamespaces();
            xsn.Add(String.Empty, String.Empty);

            ser.Serialize(writer, this, xsn);

            return writer.ToString();
        }

        public void AddWeightedValue(object value, float weight)
        {
            dictWeightedValues.Add(new WeightedValue(value, weight));
            totalWeight += weight;
        }

        public object GetWeightedValue()
        {
            double randomValue = ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextDouble();
            float targetWeight = (float)(randomValue * totalWeight);
            float currentWeight = 0;

            foreach (WeightedValue weightedValue in dictWeightedValues)
            {
                currentWeight += weightedValue.Weight;
                if (currentWeight >= targetWeight)
                {
                    return weightedValue.Value;
                }
            }
            throw new Exception("Unexpected code point reach: currentWeight = " + currentWeight + "; targetWeight = " + targetWeight);
        }
    }
}
