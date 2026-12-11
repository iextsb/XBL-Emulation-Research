using System;
using System.Collections.Generic;
using System.Xml;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.Utilities;

namespace MessagingTest
{
    public struct ProbabilityEntry
    {
        public int Probability;     // Actual probability, e.g. 5 (5%)
        public int RangeLowerBound; // Beginning of the "hit zone" for a random number 0-99
        public int RangeUpperBound; // End of the "hit zone" for a random number 0-99
    }

    public class MessagingTestConfig
    {
        // Probabilities for each message type
        static Dictionary<byte, ProbabilityEntry> m_MessageTypes = new Dictionary<byte, ProbabilityEntry>();

        // Probabilities for message sub types
        static Dictionary<byte, Dictionary<string, ProbabilityEntry>> m_MessageSubTypes =
            new Dictionary<byte, Dictionary<string, ProbabilityEntry>>();

        // Probabilities for initial message counts
        static Dictionary<int, ProbabilityEntry> m_InitialCounts = new Dictionary<int, ProbabilityEntry>();

        // Probabilities for number of message recipients
        static Dictionary<int, ProbabilityEntry> m_RecipientCounts = new Dictionary<int, ProbabilityEntry>();

        // Map of message type strings to their bytecode equivalents
        static Dictionary<string, byte> m_TypeMap = new Dictionary<string, byte>();

        // General probability settings
        static Dictionary<string, int> m_GeneralProbabilities = new Dictionary<string, int>();

        public static int DeleteBlockChance
        {
            get
            {
                return m_GeneralProbabilities["DeleteBlockChance"];
            }
        }

        public static int InviteBlockChance
        {
            get
            {
                return m_GeneralProbabilities["InviteBlockChance"];
            }
        }

        public static int InviteDeclineChance
        {
            get
            {
                return m_GeneralProbabilities["InviteDeclineChance"];
            }
        }

        static MessagingTestConfig()
        {
            m_TypeMap.Add("Personal", XonPresNoti.MSG_TYPE_PERSONAL_MESSAGE);
            m_TypeMap.Add("GameInvite", XonPresNoti.MSG_TYPE_GAME_INVITE);
            m_TypeMap.Add("PartyInvite", XonPresNoti.MSG_TYPE_PARTY_CHAT_INVITE);
            m_TypeMap.Add("FriendRequest", XonPresNoti.MSG_TYPE_FRIEND_REQUEST);
            m_TypeMap.Add("TitleCustom", XonPresNoti.MSG_TYPE_TITLE_CUSTOM);
            m_TypeMap.Add("QuickChat", XonPresNoti.MSG_TYPE_QUICK_CHAT_INVITE);
            m_TypeMap.Add("VideoChat", XonPresNoti.MSG_TYPE_VIDEO_CHAT_INVITE);
            m_TypeMap.Add("LiveMessage", XonPresNoti.MSG_TYPE_LIVE_MESSAGE);
        }

        public static int GetMessageTypeProbability(byte msgType)
        {
            if (m_MessageTypes.ContainsKey(msgType))
                return m_MessageTypes[msgType].Probability;
            else
                return 0;
        }

        public static int GetInitialCountProbability(int msgCount)
        {
            if (m_InitialCounts.ContainsKey(msgCount))
                return m_InitialCounts[msgCount].Probability;
            else
                return 0;
        }

        public static byte GetRandomMessageType()
        {
            int randNum = RandomEx.GlobalRandGen.Next(100);

            foreach (KeyValuePair<byte, ProbabilityEntry> kvp in m_MessageTypes)
            {
                if (randNum >= kvp.Value.RangeLowerBound && randNum <= kvp.Value.RangeUpperBound)
                    return kvp.Key;
            }

            // Should never happen
            DisplayProbabilities<byte>(m_MessageTypes, "Message Types");
            throw new ApplicationException("Could not find suitable MessageType for randNum " + randNum.ToString());
        }

        public static int GetRandomInitialCount()
        {
            int randNum = RandomEx.GlobalRandGen.Next(100);

            foreach (KeyValuePair<int, ProbabilityEntry> kvp in m_InitialCounts)
            {
                if (randNum >= kvp.Value.RangeLowerBound && randNum <= kvp.Value.RangeUpperBound)
                    return kvp.Key;
            }

            // Should never happen
            DisplayProbabilities<int>(m_InitialCounts, "Initial Counts");
            throw new ApplicationException("Could not find suitable InitialCount for randNum " + randNum.ToString());
        }

        public static int GetRandomRecipientCount()
        {
            int randNum = RandomEx.GlobalRandGen.Next(100);

            foreach (KeyValuePair<int, ProbabilityEntry> kvp in m_RecipientCounts)
            {
                if (randNum >= kvp.Value.RangeLowerBound && randNum <= kvp.Value.RangeUpperBound)
                    return kvp.Key;
            }

            // Should never happen
            DisplayProbabilities<int>(m_RecipientCounts, "Recipient Counts");
            throw new ApplicationException("Could not find suitable RecipientCount for randNum " + randNum.ToString());
        }

        public static string GetRandomMessageSubType(byte msgType)
        {
            int randNum = RandomEx.GlobalRandGen.Next(100);

            foreach (KeyValuePair<string, ProbabilityEntry> kvp in m_MessageSubTypes[msgType])
            {
                if (randNum >= kvp.Value.RangeLowerBound && randNum <= kvp.Value.RangeUpperBound)
                    return kvp.Key;
            }

            // Should never happen
            throw new ApplicationException("Could not find suitable MessageSubType for randNum " + randNum.ToString() + ", msgType " + msgType.ToString());
        }

        public static void DisplayProbabilities<TKey>(Dictionary<TKey, ProbabilityEntry> dict, string name)
        {
            Global.RO.Info("--== {0} ==--", name);
            foreach (KeyValuePair<TKey, ProbabilityEntry> kvp in dict)
            {
                Global.RO.Info(
                    "{0,3}, {1,3}%, {2,3} - {3,3}",
                    kvp.Key,
                    kvp.Value.Probability,
                    kvp.Value.RangeLowerBound,
                    kvp.Value.RangeUpperBound
                    );
            }
        }

        public static void Initialize(XmlDocument xmlConfig)
        {
            m_MessageTypes.Clear();
            m_MessageSubTypes.Clear();
            m_InitialCounts.Clear();
            m_RecipientCounts.Clear();
            m_GeneralProbabilities.Clear();

            XmlNode nodeStress = xmlConfig.SelectSingleNode("descendant::MessagingStress");

            // Config data must exist, we don't hardcode defaults
            if (nodeStress == null)
                throw new XmlException("Missing node MessagingStress");

            // TODO - A lot of the following validation can be handled with an XSD

            ParseMessageTypes(nodeStress);
            ParseMessageSubTypes(nodeStress);
            ParseInitialCounts(nodeStress);
            ParseMessageRecipients(nodeStress);
            ParseGeneralProbabilityOptions(nodeStress);
        }

        private static void ParseMessageTypes(XmlNode stressNode)
        {
            int totalTypesPercentage = 0;

            XmlNode nodeCurrent = stressNode.SelectSingleNode("MessageTypes");
            if (nodeCurrent == null)
                throw new XmlException("Missing node MessagingStress -> MessageTypes");

            // Parse the message type probabilities
            foreach (XmlNode node in nodeCurrent.SelectNodes("Probability"))
            {
                XmlAttribute nameAttribute = node.Attributes["name"];
                if (nameAttribute == null)
                    throw new XmlException("Missing name attribute on MessageTypes element");

                string name = nameAttribute.Value;

                // Ensure the name is valid
                if (!m_TypeMap.ContainsKey(name))
                    throw new XmlException("Invalid attribute value \"" + name + "\" on MessageTypes element");

                byte msgType = m_TypeMap[name];

                // See if it is a dupe
                if (m_MessageTypes.ContainsKey(msgType))
                    throw new XmlException("MessageType probability has already been specified for type \"" + name + "\"");

                // Save the data
                ProbabilityEntry probability = new ProbabilityEntry();
                probability.Probability = int.Parse(node.InnerText);
                probability.RangeLowerBound = totalTypesPercentage;
                probability.RangeUpperBound = totalTypesPercentage + probability.Probability - 1;

                m_MessageTypes.Add(msgType, probability);

                totalTypesPercentage += probability.Probability;
            }

            // The probabilities should total 100%
            if (totalTypesPercentage != 100)
                throw new XmlException("Total probability for MessageTypes expected 100%, got " + totalTypesPercentage.ToString() + "%");
        }

        private static void ParseMessageSubTypes(XmlNode stressNode)
        {
            XmlNode nodeCurrent = stressNode.SelectSingleNode("MessageSubTypes");

            // Missing this node is non-fatal; all MessageTypes will yield one subtype,
            // "Normal", with a probability of 100%
            if (nodeCurrent == null)
                return;

            foreach (XmlNode nodeType in nodeCurrent.ChildNodes)
            {
                string typeName = nodeType.Name;

                if (!m_TypeMap.ContainsKey(typeName))
                    throw new XmlException("Unrecognized element " + typeName + " in MessageSubTypes");

                byte msgType = m_TypeMap[typeName];

                if (m_MessageSubTypes.ContainsKey(msgType))
                    throw new XmlException("Duplicate " + typeName + " elements in MessageSubTypes");

                m_MessageSubTypes.Add(msgType, new Dictionary<string, ProbabilityEntry>());

                int totalSubTypePercentage = 0;

                foreach (XmlNode node in nodeType.SelectNodes("Probability"))
                {
                    if (node.Name != "Probability")
                        throw new XmlException("Unrecognized element " + node.Name + " in MessageSubTypes -> " + typeName);

                    XmlAttribute nameAttribute = node.Attributes["name"];
                    if (nameAttribute == null)
                        throw new XmlException("Missing name attribute on InitialCounts element");

                    string subTypeName = nameAttribute.Value;
                    int subTypeValue = int.Parse(node.InnerText);

                    ProbabilityEntry probability = new ProbabilityEntry();
                    probability.Probability = subTypeValue;
                    probability.RangeLowerBound = totalSubTypePercentage;
                    probability.RangeUpperBound = totalSubTypePercentage + probability.Probability - 1;

                    m_MessageSubTypes[msgType].Add(subTypeName, probability);
                    totalSubTypePercentage += probability.Probability;
                }

                if (totalSubTypePercentage != 100)
                    throw new XmlException("Total probability for MessageTypes expected 100%, got " + totalSubTypePercentage.ToString() + "%");
            }

            // For any message types that were not listed, create a single probability
            // of 100% for "Normal"
            foreach (KeyValuePair<string, byte> kvp in m_TypeMap)
            {
                if (!m_MessageSubTypes.ContainsKey(kvp.Value))
                {
                    m_MessageSubTypes.Add(kvp.Value, new Dictionary<string, ProbabilityEntry>());
                    ProbabilityEntry probability = new ProbabilityEntry();
                    probability.Probability = 100;
                    probability.RangeLowerBound = 0;
                    probability.RangeUpperBound = 99;
                    m_MessageSubTypes[kvp.Value].Add("Normal", probability);
                }
            }
        }

        private static void ParseInitialCounts(XmlNode stressNode)
        {
            int totalCountsPercentage = 0;

            XmlNode nodeCurrent = stressNode.SelectSingleNode("InitialCounts");
            if (nodeCurrent == null)
                throw new XmlException("Missing node MessagingStress -> InitialCounts");

            foreach (XmlNode node in nodeCurrent.SelectNodes("Probability"))
            {
                XmlAttribute nameAttribute = node.Attributes["name"];
                if (nameAttribute == null)
                    throw new XmlException("Missing name attribute on InitialCounts element");

                string name = nameAttribute.Value;

                // Both the name and the value should be integers
                int nameValue = int.Parse(name);
                int nameProbability = int.Parse(node.InnerText);

                // See if it is a dupe
                if (m_InitialCounts.ContainsKey(nameValue))
                    throw new XmlException("InitialCount probability has already been specified for count " + nameValue.ToString());

                // Save the data
                ProbabilityEntry probability = new ProbabilityEntry();
                probability.Probability = nameProbability;
                probability.RangeLowerBound = totalCountsPercentage;
                probability.RangeUpperBound = totalCountsPercentage + probability.Probability - 1;

                m_InitialCounts.Add(nameValue, probability);

                totalCountsPercentage += nameProbability;
            }

            if (totalCountsPercentage != 100)
                throw new XmlException("Total probability for InitialCounts expected 100%, got " + totalCountsPercentage.ToString() + "%");
        }

        private static void ParseMessageRecipients(XmlNode stressNode)
        {
            int totalRecipientsPercentage = 0;

            XmlNode nodeCurrent = stressNode.SelectSingleNode("MessageRecipients");
            if (nodeCurrent == null)
                throw new XmlException("Missing node MessagingStress -> MessageRecipients");

            foreach (XmlNode node in nodeCurrent.SelectNodes("Probability"))
            {
                XmlAttribute nameAttribute = node.Attributes["name"];
                if (nameAttribute == null)
                    throw new XmlException("Missing name attribute on MessageRecipients element");

                string name = nameAttribute.Value;

                // Both the name and the value should be integers
                int nameValue = int.Parse(name);
                int nameProbability = int.Parse(node.InnerText);

                // See if it is a dupe
                if (m_RecipientCounts.ContainsKey(nameValue))
                    throw new XmlException("MessageRecipients probability has already been specified for count " + nameValue.ToString());

                // Save the data
                ProbabilityEntry probability = new ProbabilityEntry();
                probability.Probability = nameProbability;
                probability.RangeLowerBound = totalRecipientsPercentage;
                probability.RangeUpperBound = totalRecipientsPercentage + probability.Probability - 1;

                m_RecipientCounts.Add(nameValue, probability);

                totalRecipientsPercentage += nameProbability;
            }

            if (totalRecipientsPercentage != 100)
                throw new XmlException("Total probability for MessageRecipients expected 100%, got " + totalRecipientsPercentage.ToString() + "%");
        }

        private static void ParseGeneralProbabilityOptions(XmlNode stressNode)
        {
            string[] generalProbabilityOptions = new string[] {
                "DeleteBlockChance",
                "InviteBlockChance",
                "InviteDeclineChance"
            };

            foreach (string generalProbabilityOption in generalProbabilityOptions)
            {
                XmlNode nodeCurrent = stressNode.SelectSingleNode(generalProbabilityOption);
                if (nodeCurrent == null)
                    throw new XmlException("Missing configuration option " + generalProbabilityOption);
                m_GeneralProbabilities.Add(generalProbabilityOption, int.Parse(nodeCurrent.InnerText));
            }
        }
    }
}
