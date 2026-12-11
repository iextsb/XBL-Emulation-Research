using System;
using System.Collections;
using System.ComponentModel;
using System.IO;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace ServerTestFramework.STFTools.ConfigFiles
{
    public enum Generation
    {
        Unknown = 0,
        Xbox,
        Xenon
    }

    public struct LtcDeclarations
    {
        public const string SchemaVersion = "http://www.xboxlive.com/livetitleconfig";
    }

    [XmlType(Namespace=LtcDeclarations.SchemaVersion)]
    [XmlRoot(Namespace=LtcDeclarations.SchemaVersion, IsNullable=false)]
    public class LiveTitleConfig
    {
        public Generation   TitleGeneration;
        public uint         TitleID;
        public bool         AllowCrossPlatformPlay;

        //stats related
        public int          StatsMaxReads;
        public int          StatsMaxWrites;
        public int          StatsMaxLeaderboards;
        public bool         BountyExempt;
        public float        MuSigmaBeta;
        public float        MuSigmaTau;


        //Achievement related
        public int          MinAchievements;
        public int          MaxAchievements;
        public int          MinAchievementsWithCred;
        public int          MaxAchievementsWithCred;
        public int          MinCred;
        public int          MaxCred;
        public int          MaxUniqueAchImages;
        public int          MaxContexts;
        public int          MaxContextValues;

        public int          MaxGamerPictures;
        public int          MaxProperties;
        public int          MaxRichPresenceModes;
        public int          MaxGameModes;
        public bool         TitlePictureRequired;
        public bool         TitleMarketplacePictureRequired;

        //Alternate titleids
        public int          TitleRegion;
        public int          DiscMediaID;
        public int          LiveTitleID;
        public int          AlternateTitleID1;
        public int          AlternateTitleID2;
        public int          AlternateTitleID3;
        public int          AlternateTitleID4;
        public int          Service1;
        public int          Service1AltID;
        public int          Service2;
        public int          Service2AltID;
        public int          Service3;
        public int          Service3AltID;
        public int          Service4;
        public int          Service4AltID;

        public const uint   SkillLBIDBase = 0xfffe0000;
        public const uint   RankedLBIDBase = 0xffff0000;

        // match related
        [XmlElement("MatchServerList", typeof(string))]
        public string       MatchServerList;

        [XmlElement("MatchExpiration", typeof(Int32))]
        public int          MatchExpiration;

        [XmlElement("MatchDeleteDelaySeconds", typeof(Int32))]
        public int MatchDeleteDelaySeconds;

        [XmlElement("MatchSessionLimitJobExists", typeof(Boolean))]
        public bool MatchSessionLimitJobExists;

        [XmlElement("MatchSessionLimitEnabled", typeof(Boolean))]
        public bool MatchSessionLimitEnabled;

        [XmlElement("MatchSessionMaxAvail", typeof(Int32))]
        public int MatchSessionMaxAvail;

        [XmlElement("MatchSessionTruncateLevelAvail", typeof(Int32))]
        public int MatchSessionTruncateLevelAvail;

        [XmlElement("MatchSessionWarnLevelAvail", typeof(Int32))]
        public int MatchSessionWarnLevelAvail;

        [XmlElement("MatchSessionMaxUnavail", typeof(Int32))]
        public int MatchSessionMaxUnavail;

        [XmlElement("MatchSessionTruncateLevelUnavail", typeof(Int32))]
        public int MatchSessionTruncateLevelUnavail;

        [XmlElement("MatchSessionWarnLevelUnavail", typeof(Int32))]
        public int MatchSessionWarnLevelUnavail;

        [XmlElement("MatchSessionCleanupPeriodMinutes", typeof(Int32))]
        public int MatchSessionCleanupPeriodMinutes;

        [XmlElement("MatchSessionCleanupOffsetMinutes", typeof(Int32))]
        public int MatchSessionCleanupOffsetMinutes;

        // Miscellaneous section...
        [XmlElement("clusterid", typeof(string))]
        public string       ClusterId;

        [XmlElement("locale", typeof(string))]
        public string       Locale;

        [XmlElement(ElementName="LeaderboardConfigs", Type=typeof(LeaderboardConfigs), IsNullable=false, Form=XmlSchemaForm.Qualified, Namespace=LtcDeclarations.SchemaVersion)]
        public LeaderboardConfigs LeaderboardConfigs;

        /// <summary>
        /// Creates a LiveTitleConfig object from an LTC file
        /// </summary>
        /// <param name="ltcFile">Path and name of the LTC file to de-serialize.</param>
        /// <returns>A LiveTitleConfig object that represents the file.</returns>
        public static LiveTitleConfig FromXml(string ltcFile)
        {
            if (ltcFile == null)
            {
                throw new ArgumentNullException("ltcFile");
            }

            if (!File.Exists(ltcFile))
            {
                return null;
            }

            LiveTitleConfig ltc = null;
            StreamReader reader = null;
            try
            {
                reader = new StreamReader(ltcFile);
                ltc = FromXml(reader);
            }
            finally
            {
                if (reader != null)
                {
                    reader.Close();
                }
            }

            return ltc;
        }

        /// <summary>
        /// Deserializes LTC XML into a LiveTitleConfig object.
        /// </summary>
        /// <param name="xml">A TextReader object that holds the LTC XML.</param>
        /// <returns>A LiveTitleConfig object that represents the LTC data</returns>
        public static LiveTitleConfig FromXml(TextReader xml)
        {
            if (xml == null)
            {
                return null;
            }

            XmlTextReader xmlReader = null;
            XmlSerializer serializer = null;
            LiveTitleConfig ltc = null;
            try
            {
                xmlReader = new XmlTextReader(xml);
                serializer = new XmlSerializer(typeof(LiveTitleConfig));
                ltc = (serializer.Deserialize(xmlReader) as LiveTitleConfig);
            }
            finally
            {
                if (xmlReader != null)
                {
                    xmlReader.Close();
                }
            }

            return ltc;
        }

        /// <summary>
        /// Serailizes the LiveTitleConfig object to an LTC file
        /// </summary>
        /// <param name="ltcFile">Path and name of the target LTC file</param>
        public void ToXml(string ltcFile)
        {
            if (ltcFile == null)
            {
                throw new ArgumentNullException("ltcFile");
            }

            /*
             * We need to go through the pain of creating an XmlDocument from
             * the serialized XML stream so that when we can duplicate the
             * format of the LTC file when it's saved from LiveTitle.
             */
            StringWriter sw = new StringWriter();
            XmlDocument doc = new XmlDocument();
            XmlTextWriter xtw = new XmlTextWriter(ltcFile, System.Text.Encoding.Unicode);
            xtw.Formatting = Formatting.Indented;
            xtw.Indentation = 2;
            xtw.IndentChar = ' ';
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(LiveTitleConfig));
                serializer.Serialize(sw, this);
                doc.LoadXml(sw.ToString());
                doc.Save(xtw);
            }
            finally
            {
                xtw.Close();
                sw.Close();
            }
        }
    }

    [XmlType(TypeName="LeaderboardConfigs",Namespace=LtcDeclarations.SchemaVersion),Serializable]
    public class LeaderboardConfigs
    {
        [XmlElement(ElementName="LeaderboardConfig",Type=typeof(LeaderboardConfig),IsNullable=false,Form=XmlSchemaForm.Qualified,Namespace=LtcDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public LeaderboardConfigCollection _leaderboardConfigCollection;

        [XmlIgnore]
        public LeaderboardConfigCollection LeaderboardConfigCollection
        {
            get
            {
                if (_leaderboardConfigCollection == null) _leaderboardConfigCollection = new LeaderboardConfigCollection();
                return _leaderboardConfigCollection;
            }
            set { _leaderboardConfigCollection = value; }
        }

        public LeaderboardConfigs()
        {
        }
    }

    [Serializable]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class LeaderboardConfigCollection : ArrayList
    {
        public LeaderboardConfig Add(LeaderboardConfig obj)
        {
            base.Add(obj);
            return obj;
        }

        public LeaderboardConfig Add()
        {
            return Add(new LeaderboardConfig());
        }

        public void Insert(int index, LeaderboardConfig obj)
        {
            base.Insert(index, obj);
        }

        public void Remove(LeaderboardConfig obj)
        {
            base.Remove(obj);
        }

        new public LeaderboardConfig this[int index]
        {
            get { return base[index] as LeaderboardConfig; }
            set { base[index] = value; }
        }

        public LeaderboardConfigCollection()
        {
        }
    }

    public class LeaderboardConfig
    {
        [XmlAttribute()]
        public int LeaderboardID;

        [XmlAttribute()]
        public string HostingLbs;

        [XmlAttribute()]
        public bool IsCompetition = false;
    }
}
