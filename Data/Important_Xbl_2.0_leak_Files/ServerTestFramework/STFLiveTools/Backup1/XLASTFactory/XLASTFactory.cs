using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using System.Text;
using ServerTestFramework.Utilities;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public enum XLASTTitleType
    {
        SystemTitle = 0,
        FullGame,
        DemoTitle,
        ArcadeTitle
    }

    public enum XLASTLanguage
    {
        English = 0,
        French,
        German,
        Italian,
        Japanese,
        Korean,
        Polish,
        Portuguese,
        Russian,
        Spanish,
        TraditionalChinese
    }

    public partial class XLASTFactory
    {
        public static XLASTSchemaVersion SchemaVersion00 = new XLASTSchemaVersion(1, 0);
        public static XLASTSchemaVersion SchemaVersion01 = new XLASTSchemaVersion(1, 1);
        public static XLASTSchemaVersion SchemaVersion02 = new XLASTSchemaVersion(1, 2);
        public static XLASTSchemaVersion SchemaVersion03 = new XLASTSchemaVersion(1, 3);
        
        // These are the CLSIDs used in XLAST files
        private static string GameConfigProjectCLSID = "{77E1A64F-5837-489B-AF8E-E4BA0FDACE7D}";
        private static string LocalizedStringsCLSID = "{BB833025-27FE-4BBD-87B6-DECD32039CED}";
        private static string LocalizedStringCLSID = "{F88D7D87-B2C0-452D-977D-297D70400AFF}";
        private static string PresenceCLSID = "{4EDB88EF-4341-49E4-B0AC-80CEA33F8EB8}";
        private static string PresenceModeCLSID = "{B94DA191-595F-40BB-99F1-3A78DAD90D9F}";
        private static string PropertiesCLSID = "{84CF9B0C-8512-4E46-B20F-D26A55A7AC6E}";
        private static string PropertyCLSID = "{43CE4FA7-6DE9-4F37-A929-49BFE63CBAAA}";
        private static string ContextsCLSID = "{7F6BA3D8-BB76-46CC-AD28-A4E0C8D6E1EF}";
        private static string ContextCLSID = "{7F343825-DBB8-4BC0-ACF2-533263622341}";
        private static string GameModesCLSID = "{A4C90625-725A-4DD2-B26B-E7F33F9DA808}";
        private static string ImagesCLSID = "{5B5F14C2-99F6-409A-BE85-15137524035C}";
        private static string GamerPicturesCLSID = "{3A23EFFB-83E1-415E-A7F2-1BD3004F83F5}";
        private static string AchievementsCLSID = "{42B49E61-A989-4D38-A1E3-74859D420C15}";
        private static string AchievementCLSID = "{3B0C2ED0-B7E7-4129-B35D-A90639E96DAC}";
        private static string StatsViewsCLSID = "{7FD2B836-2D93-490B-96C9-AEE936158AE8}";
        private static string StatsViewCLSID = "{6B341F2D-7A8A-43BC-AABF-949D6B9F28C7}";
        private static string MatchmakingCLSID = "{9D99E88A-2774-422A-8558-9B7487A37732}";
        private static string ConstantsCLSID = "{9DEE98C4-441C-4103-861B-464DF03B36B1}";
        private static string SchemaCLSID = "{7134D48F-9957-4515-850B-A7426E51345F}";
        private static string QueriesCLSID = "{50783AEA-2512-4F78-938B-F8DB911A0F9A}";
        private static string QueryCLSID = "{7FEE4CB1-F3F0-48BF-9CA1-F1B2306E32E3}";

        private RandomEx _rnd = new RandomEx();

        public XLASTFactory()
        {
            InitLocalizedStrings();
        }

        public XboxLiveSubmissionProject Create(XLASTSchemaVersion schema)
        {
            XboxLiveSubmissionProject xlast = new XboxLiveSubmissionProject();
            xlast.Version = "2.00.0000.0";
            xlast.GameConfigProject.clsid = GameConfigProjectCLSID;
            xlast.GameConfigProject.schemaVersion = schema.ToString();
            xlast.GameConfigProject.projectVersion = "1.00.0000.0";
            return xlast;
        }
        public XboxLiveSubmissionProject Create(XLASTSchemaVersion schema, XLASTTitleType titleType)
        {
            XboxLiveSubmissionProject xlast = new XboxLiveSubmissionProject();
            xlast.Version = "2.00.0000.0";
            xlast.GameConfigProject.clsid = GameConfigProjectCLSID;
            xlast.GameConfigProject.schemaVersion = schema.ToString();
            xlast.GameConfigProject.projectVersion = "1.00.0000.0";
            xlast.GameConfigProject.titleType = (uint)titleType;
            return xlast;
        }
        public XboxLiveSubmissionProject Create(XLASTSchemaVersion schema, XLASTTitleType titleType,
            uint titleId, string titleName, XLASTLanguage defaultLanguage)
        {
            XboxLiveSubmissionProject xlast = new XboxLiveSubmissionProject();
            xlast.Version = "2.00.0000.0";
            xlast.GameConfigProject.clsid = GameConfigProjectCLSID;
            xlast.GameConfigProject.schemaVersion = schema.ToString();
            xlast.GameConfigProject.projectVersion = "1.00.0000.0";
            xlast.GameConfigProject.titleType = (uint)titleType;
            xlast.GameConfigProject.titleName = titleName;
            xlast.GameConfigProject.titleId = "0x" + titleId.ToString("X8");

            CreateLocalizedStrings(xlast, defaultLanguage); // This one must come first
            CreateImages(xlast);
            CreateProductInformation(xlast);
            CreatePresence(xlast);
            CreateProperties(xlast);
            CreateContexts(xlast);
            CreateGameModes(xlast);
            CreateAchievements(xlast);
            CreateGamerPictures(xlast);
            CreateMatchmaking(xlast);
            if (titleType == XLASTTitleType.ArcadeTitle)
            {
                CreateStatsViews(xlast);
            }

            return xlast;
        }

        public void UpdateVersion(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            string[] ver = xlast.GameConfigProject.projectVersion.Split('.');
            xlast.GameConfigProject.projectVersion = string.Format("{0}.{1}.{2:d4}.{3}", ver[0], ver[1], (ushort.Parse(ver[2]) + 1), ver[3]);
        }

        /// <summary>
        /// Static method to deserialize an XLAST file into a hierarchy of objects.
        /// </summary>
        /// <param name="xlastFile">The name of the XLAST file to deserialize.</param>
        /// <returns>An XboxLiveSubmissionProject object that describes the XLAST file.</returns>
        //public static XboxLiveSubmissionProject FromXml(string xlastFile)
        //{
        //    if (xlastFile == null)
        //    {
        //        throw new ArgumentNullException("xlastFile");
        //    }

        //    if (!File.Exists(xlastFile))
        //    {
        //        return null;
        //    }

        //    StreamReader reader = null;
        //    XboxLiveSubmissionProject xlast = null;
        //    try
        //    {
        //        reader = new StreamReader(xlastFile);
        //        xlast = FromXml(reader);
        //    }
        //    finally
        //    {
        //        if (reader != null)
        //        {
        //            reader.Close();
        //        }
        //    }

        //    return xlast;
        //}

        /// <summary>
        /// Static method to deserialize an XLAST XML stream into a hierarchy of objects.
        /// </summary>
        /// <param name="xlastXml">A TextReader object that contains the raw XML of an XLAST file.</param>
        /// <returns>An XboxLiveSubmissionProject object that describes the XLAST XML data.</returns>
        //public static XboxLiveSubmissionProject FromXml(TextReader xlastXml)
        //{
        //    if (xlastXml == null)
        //    {
        //        return null;
        //    }

        //    XmlTextReader xmlReader = null;
        //    XmlSerializer serializer = null;
        //    XboxLiveSubmissionProject xlast = null;
        //    try
        //    {
        //        xmlReader = new XmlTextReader(xlastXml);
        //        serializer = new XmlSerializer(typeof(XboxLiveSubmissionProject));
        //        xlast = (serializer.Deserialize(xmlReader) as XboxLiveSubmissionProject);
        //    }
        //    finally
        //    {
        //        if (xmlReader != null)
        //        {
        //            xmlReader.Close();
        //        }
        //    }

        //    return xlast;
        //}

        //public static void ToXml(XboxLiveSubmissionProject xlast, string xlastFile)
        //{
        //    if (xlastFile == null)
        //    {
        //        throw new ArgumentNullException("xlastFile");
        //    }
        //    if (xlast == null)
        //    {
        //        throw new ArgumentNullException("xlast");
        //    }

        //    /*
        //     * We need to go through the pain of creating an XmlDocument from
        //     * the serialized XML stream so that when we can duplicate the
        //     * format of the XLAST file when it's saved from XLAST.
        //     */
        //    StringWriter sw = new StringWriter();
        //    XmlDocument doc = new XmlDocument();
        //    XmlTextWriter xtw = new XmlTextWriter(xlastFile, System.Text.Encoding.Unicode);
        //    xtw.Formatting = Formatting.Indented;
        //    xtw.Indentation = 1;
        //    xtw.IndentChar = (char)0x9;
        //    try
        //    {
        //        XmlSerializer serializer = new XmlSerializer(typeof(XboxLiveSubmissionProject));
        //        serializer.Serialize(sw, xlast);
        //        doc.LoadXml(sw.ToString());
        //        doc.Save(xtw);
        //    }
        //    finally
        //    {
        //        xtw.Close();
        //        sw.Close();
        //    }
        //}
    }

    public sealed class XLASTSchemaVersion
    {
        private byte _major;
        private byte _minor;

        public XLASTSchemaVersion(byte major, byte minor)
        {
            _major = major;
            _minor = minor;
        }

        public byte Major
        {
            get { return _major; }
        }

        public byte Minor
        {
            get { return _minor; }
        }

        public override string ToString()
        {
 	         return string.Format("{0}.{1:00}.0000.0", _major, _minor);
        }

        public override bool Equals(object obj)
        {
            if (obj is XLASTSchemaVersion)
            {
                return ((obj as XLASTSchemaVersion)._major == _major &&
                        (obj as XLASTSchemaVersion)._minor == _minor);
            }
            return false;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }
}
