using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using System.Collections;
using System.Xml.Schema;
using System.ComponentModel;

namespace ServerTestFramework.STFTools.ConfigFiles
{
    public struct XscDeclarations
    {
        public const string SchemaVersion = "http://www.xboxlive.com";
    }

    [Serializable]
    public enum ContainerType
    {
        [XmlEnum("individual")] Individual,
        [XmlEnum("units")] Units,
        [XmlEnum("competitions")] Competitions
    }

    [XmlType(IncludeInSchema=false)]
    public enum ContainerClassChoices
    {
        Leaderboard,
        LeaderboardTemplate
    }

    /// <summary>
    /// Root class for the Xbox1 Leaderboard Configuration (XSC) file hierarchy.
    /// </summary>
    [XmlRoot(ElementName="Title",Namespace=XscDeclarations.SchemaVersion,IsNullable=false),Serializable]
    public class XboxLeaderboardConfiguration
    {
        [XmlAttribute(AttributeName="TitleID",DataType="string")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public string _titleId;

        /// <summary>
        /// The value ot the TitleID attribute of the Title element
        /// </summary>
        [XmlIgnore]
        public string TitleId
        {
            get { return _titleId; }
            set { _titleId = value; }
        }

        [XmlAttribute(AttributeName="UnitLeaderboardDecayConstant", DataType="int")]
        public int _unitLeaderboardDecayConstant;

        /// <summary>
        /// The value of the UnitLeaderboardDecayConstant attribute of the Title element
        /// </summary>
        [XmlIgnore]
        public int UnitLeaderboardDecayConstant
        {
            get { return _unitLeaderboardDecayConstant; }
            set { _unitLeaderboardDecayConstant = value; }
        }

        [XmlAttribute(AttributeName="Version",DataType="string")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public string _version;

        /// <summary>
        /// The value of the Version attribute of the Title element
        /// </summary>
        [XmlIgnore]
        public string Version
        {
            get { return _version; }
            set { _version = value; }
        }

        [XmlAttribute(AttributeName="Default_Locale",DataType="string")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public string _defaultLocale;

        /// <summary>
        /// The value of the Default_Locale attribute of the Title element
        /// </summary>
        [XmlIgnore]
        public string DefaultLocale
        {
            get { return _defaultLocale; }
            set { _defaultLocale = value; }
        }

        [XmlElement(Type=typeof(XscLeaderboardContainer),ElementName="LeaderboardContainer",IsNullable=false,Form=XmlSchemaForm.Qualified,Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscLeaderboardContainerCollection _leaderboardContainers;

        /// <summary>
        /// Collection of XscLeaderboardContainer objects that represent the three possible types of leaderboards in the file
        /// </summary>
        [XmlIgnore]
        public XscLeaderboardContainerCollection LeaderboardContainers
        {
            get
            {
                if (_leaderboardContainers == null) _leaderboardContainers = new XscLeaderboardContainerCollection();
                return _leaderboardContainers;
            }
            set { _leaderboardContainers = value; }
        }

        public XboxLeaderboardConfiguration()
        {
        }

        /// <summary>
        /// Static method to deserialize an XSC file into a class hierarchy
        /// </summary>
        /// <param name="xscFile">Full path and filename of the XSC file to deserialize</param>
        /// <returns>Returns an XboxLeaderboardConfiguration object defining the XSC file</returns>
        /// <example>
        /// XboxLeaderboardConfiguration xsc = XboxLeaderboardConfiguration.FromXml("FFFFAB08.XSC");
        /// </example>
        public static XboxLeaderboardConfiguration FromXml(string xscFile)
        {
            if (xscFile == null)
            {
                throw new ArgumentNullException("xscFile");
            }
            
            if (!File.Exists(xscFile))
            {
                return null;
            }

            StreamReader reader = null;
            XboxLeaderboardConfiguration xsc = null;
            try
            {
                reader = new StreamReader(xscFile);
                xsc = FromXml(reader);
            }
            finally
            {
                if (reader != null)
                {
                    reader.Close();
                }
            }

            return xsc;
        }

        /// <summary>
        /// Static method to deserialize raw XSC xml into a class hierarchy
        /// </summary>
        /// <param name="xscXml">A TextReader-derived object that contains the XSC XML to deserialize</param>
        /// <returns>Returns an XboxLeaderboardConfiguration object defining the XSC XML</returns>
        /// <example>
        /// StreamReader reader = new StreamReader("FFFFAB08.XSC");
        /// XboxLeaderboardConfiguration xsc = XboxLeaderboardConfiguration.FromXml(reader);
        /// </example>
        public static XboxLeaderboardConfiguration FromXml(TextReader xscXml)
        {
            if (xscXml == null)
            {
                return null;
            }

            XmlTextReader xmlReader = null;
            XmlSerializer serializer = null;
            XboxLeaderboardConfiguration xsc = null;
            try
            {
                xmlReader = new XmlTextReader(xscXml);
                serializer = new XmlSerializer(typeof(XboxLeaderboardConfiguration));
                xsc = (serializer.Deserialize(xmlReader) as XboxLeaderboardConfiguration);
            }
            finally
            {
                if (xmlReader != null)
                {
                    xmlReader.Close();
                }
            }

            return xsc;
        }

        /// <summary>
        /// Serializes Xbox1 leaderboard configuration data into an XSC file
        /// </summary>
        /// <param name="xscFile">Full path and filename to which the XML data should be serialized</param>
        public void ToXml(string xscFile)
        {
            if (xscFile == null)
            {
                throw new ArgumentNullException("xscFile");
            }

            StreamWriter stream = new StreamWriter(xscFile);
            StringWriter sw = new StringWriter();
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(XboxLeaderboardConfiguration));
                serializer.Serialize(sw, this);
                stream.WriteLine(sw);
            }
            finally
            {
                stream.Close();
                sw.Close();
            }
        }
    }

    /// <summary>
    /// A collection of Leaderboard Containers in an XSC file.
    /// </summary>
    [Serializable]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class XscLeaderboardContainerCollection : ArrayList
    {
        /// <summary>
        /// Adds an existing XscLeaderboardContainer object to the collection
        /// </summary>
        /// <param name="obj">An existing XscLeaderboardContainer object</param>
        /// <returns>The added object</returns>
        public XscLeaderboardContainer Add(XscLeaderboardContainer obj)
        {
            base.Add(obj);
            return obj;
        }

        /// <summary>
        /// Creates a new XscLeaderboardContainer object and adds it to the collection
        /// </summary>
        /// <returns>The newly created object</returns>
        public XscLeaderboardContainer Add()
        {
            return Add(new XscLeaderboardContainer());
        }

        /// <summary>
        /// Inserts an existing XscLeaderboardContainer object into the collection
        /// </summary>
        /// <param name="index">0-based index at which the XscLeaderboardContainer object should be inserted</param>
        /// <param name="obj">The XscLeaderboardContainer object to insert</param>
        public void Insert(int index, XscLeaderboardContainer obj)
        {
            base.Insert(index, obj);
        }

        /// <summary>
        /// Removes the first occurance of the specified XscLeaderboardContainer object from the collection
        /// </summary>
        /// <param name="obj">The XscLeaderboardContainer object to remove</param>
        public void Remove(XscLeaderboardContainer obj)
        {
            base.Remove(obj);
        }

        new public XscLeaderboardContainer this[int index]
        {
            get { return base[index] as XscLeaderboardContainer; }
            set { base[index] = value; }
        }
    }

    [XmlType(TypeName="LeaderboardContainer",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscLeaderboardContainer
    {
        [XmlAttribute(AttributeName="type")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ContainerType _type;

        [XmlIgnore]
        public ContainerType Type
        {
            get { return _type; }
            set { _type = value; }
        }

        [XmlIgnore]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ContainerClassChoices [] _ContainerClassTypes;

        [XmlElement(Type=typeof(XscLeaderboard),ElementName="Leaderboard",IsNullable=false,Form=XmlSchemaForm.Qualified,Namespace=XscDeclarations.SchemaVersion)]
        [XmlElement(Type=typeof(XscLeaderboard),ElementName="LeaderboardTemplate",IsNullable=false,Form=XmlSchemaForm.Qualified,Namespace=XscDeclarations.SchemaVersion)]
        [XmlChoiceIdentifier("_ContainerClassTypes")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscLeaderboard [] _leaderboards;

        [XmlIgnore]
        public XscLeaderboard [] Leaderboards
        {
            get { return _leaderboards; }
            set { _leaderboards = value; }
        }

        public XscLeaderboardContainer()
        {
        }
    }

    [Serializable]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class XscLeaderboardCollection : ArrayList
    {
        public XscLeaderboard Add(XscLeaderboard obj)
        {
            base.Add(obj);
            return obj;
        }

        public XscLeaderboard Add()
        {
            return Add(new XscLeaderboard());
        }

        public void Insert(int index, XscLeaderboard obj)
        {
            base.Insert(index, obj);
        }

        public void Remove(XscLeaderboard obj)
        {
            base.Remove(obj);
        }

        new public XscLeaderboard this[int index]
        {
            get { return base[index] as XscLeaderboard; }
            set { base[index] = value; }
        }
    }

    [XmlType(TypeName="Leaderboard",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscLeaderboard
    {
        [XmlAttribute(AttributeName="ID",DataType="unsignedShort")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ushort _id;

        [XmlIgnore]
        public ushort Id
        {
            get { return _id; }
            set { _id = value; }
        }

        [XmlElement("Reset", typeof(ushort))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ushort _reset;

        [XmlIgnore]
        public ushort Reset
        {
            get { return _reset; }
            set { _reset = value; }
        }

        [XmlElement("TopOneHundred", typeof(Boolean))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public bool _topOneHundred;

        [XmlIgnore]
        public bool TopOneHundred
        {
            get { return _topOneHundred; }
            set { _topOneHundred = value; }
        }

        [XmlElement("DecayDays", typeof(ushort))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ushort _decayDays;

        [XmlIgnore]
        public ushort DecayDays
        {
            get { return _decayDays; }
            set { _decayDays = value; }
        }

        [XmlElement("TeamsLeaderboard", typeof(Boolean))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public bool _teamsLeaderboard;

        [XmlIgnore]
        public bool TeamsLeaderboard
        {
            get { return _teamsLeaderboard; }
            set { _teamsLeaderboard = value; }
        }

        [XmlElement("Arbitrate", typeof(Boolean))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public bool _arbitrated;

        [XmlIgnore]
        public bool Arbitrated
        {
            get { return _arbitrated; }
            set { _arbitrated = value; }
        }

        [XmlElement(ElementName="Attachments", Type=typeof(XscAttachments), IsNullable=false, Form=XmlSchemaForm.Qualified, Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscAttachments _attachments;

        [XmlIgnore]
        public XscAttachments Attachments
        {
            get { return _attachments; }
            set { _attachments = value; }
        }

        [XmlElement(ElementName="ELO", Type=typeof(XscElo), IsNullable=false, Form=XmlSchemaForm.Qualified, Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscElo _elo;

        [XmlIgnore]
        public XscElo Elo
        {
            get { return _elo; }
            set { _elo = value; }
        }

        [XmlElement(ElementName="Names", Type=typeof(XscNames), IsNullable=false, Form=XmlSchemaForm.Qualified, Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscNames _names;

        [XmlIgnore]
        public XscNames Names
        {
            get { return _names; }
            set { _names = value; }
        }

        [XmlElement(ElementName="FormattedValues", Type=typeof(XscFormattedValues), IsNullable=false, Form=XmlSchemaForm.Qualified, Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscFormattedValues _formattedValues;

        [XmlIgnore]
        public XscFormattedValues FormattedValues
        {
            get { return _formattedValues; }
            set { _formattedValues = value; }
        }

        [XmlElement(ElementName="RawAttributes", Type=typeof(XscRawAttributes), IsNullable=false, Form=XmlSchemaForm.Qualified, Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscRawAttributes _rawAttributes;

        [XmlIgnore]
        public XscRawAttributes RawAttributes
        {
            get { return _rawAttributes; }
            set { _rawAttributes = value; }
        }

        public XscLeaderboard()
        {
        }
    }

    [XmlType(TypeName="Attachments",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscAttachments
    {
        [XmlElement("Uploads", typeof(ushort))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ushort _uploads;

        [XmlIgnore]
        public ushort Uploads
        {
            get { return _uploads; }
            set { _uploads = value; }
        }

        [XmlElement("Size", typeof(ushort))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ushort _size;

        [XmlIgnore]
        public ushort Size
        {
            get { return _size; }
            set { _size = value; }
        }

        public XscAttachments()
        {
        }
    }

    [XmlType(TypeName="ELO",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscElo
    {
        [XmlElement("InitialPlayerRating", typeof(uint))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public uint _initialPlayerRating;

        [XmlIgnore]
        public uint InitialPlayerRating
        {
            get { return _initialPlayerRating; }
            set { _initialPlayerRating = value; }
        }

        [XmlElement("RatingScaleFactor", typeof(ushort))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ushort _ratingScaleFactor;

        [XmlIgnore]
        public ushort RatingScaleFactor
        {
            get { return _ratingScaleFactor; }
            set { _ratingScaleFactor = value; }
        }

        [XmlElement("ExponentialBase", typeof(string))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public string _exponentialBase;

        [XmlIgnore]
        public string ExponentialBase
        {
            get { return _exponentialBase; }
            set { _exponentialBase = value; }
        }

        [XmlElement("MaxWeightRatingRangeArray", typeof(XscMaxWeightRatingRangeArray))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscMaxWeightRatingRangeArray _maxWeightRatingRangeArray;

        [XmlIgnore]
        public XscMaxWeightRatingRangeArray MaxWeightRatingRangeArray
        {
            get { return _maxWeightRatingRangeArray; }
            set { _maxWeightRatingRangeArray = value; }
        }

        public XscElo()
        {
        }
    }

    [XmlType(TypeName="MaxWeightRatingRangeArray",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscMaxWeightRatingRangeArray
    {
        [XmlElement(ElementName="MaxWeightRatingRange",Type=typeof(XscMaxWeightRatingRange),IsNullable=false,Form=XmlSchemaForm.Qualified,Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscMaxWeightRatingRangeCollection _maxWeightRatingRanges;

        [XmlIgnore]
        public XscMaxWeightRatingRangeCollection MaxWeightRatingRanges
        {
            get { return _maxWeightRatingRanges; }
            set { _maxWeightRatingRanges = value; }
        }

        public XscMaxWeightRatingRangeArray()
        {
        }
    }

    [Serializable]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class XscMaxWeightRatingRangeCollection : ArrayList
    {
        public XscMaxWeightRatingRange Add(XscMaxWeightRatingRange obj)
        {
            base.Add(obj);
            return obj;
        }

        public XscMaxWeightRatingRange Add()
        {
            return Add(new XscMaxWeightRatingRange());
        }

        public void Insert(int index, XscMaxWeightRatingRange obj)
        {
            base.Insert(index, obj);
        }

        public void Remove(XscMaxWeightRatingRange obj)
        {
            base.Remove(obj);
        }

        new public XscMaxWeightRatingRange this[int index]
        {
            get { return base[index] as XscMaxWeightRatingRange; }
            set { base[index] = value; }
        }

        public XscMaxWeightRatingRangeCollection()
        {
        }
    }

    [XmlType(TypeName="MaxWeightRatingRange",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscMaxWeightRatingRange
    {
        [XmlAttribute(AttributeName="start", DataType="unsignedInt")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public uint _start;

        [XmlIgnore]
        public uint Start
        {
            get { return _start; }
            set { _start = value; }
        }

        [XmlAttribute(AttributeName="maxweight", DataType="unsignedShort")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ushort _maxWeight;

        [XmlIgnore]
        public ushort MaxWeight
        {
            get { return _maxWeight; }
            set { _maxWeight = value; }
        }

        public XscMaxWeightRatingRange()
        {
        }
    }

    [XmlType(TypeName="Names",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscNames
    {
        [XmlElement(ElementName="LocalizedName",Type=typeof(XscLocalizedName),IsNullable=false,Form=XmlSchemaForm.Qualified,Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscLocalizedNameCollection _localizedNames;

        [XmlIgnore]
        public XscLocalizedNameCollection LocalizedNames
        {
            get
            {
                if (_localizedNames == null) _localizedNames = new XscLocalizedNameCollection();
                return _localizedNames;
            }
            set { _localizedNames = value; }
        }

        public XscNames()
        {
        }
    }

    [Serializable]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class XscLocalizedNameCollection : ArrayList
    {
        public XscLocalizedName Add(XscLocalizedName obj)
        {
            base.Add(obj);
            return obj;
        }

        public XscLocalizedName Add()
        {
            return Add(new XscLocalizedName());
        }

        public void Insert(int index, XscLocalizedName obj)
        {
            base.Insert(index, obj);
        }

        public void Remove(XscLocalizedName obj)
        {
            base.Remove(obj);
        }

        new public XscLocalizedName this[int index]
        {
            get { return base[index] as XscLocalizedName; }
            set { base[index] = value; }
        }

        public XscLocalizedNameCollection()
        {
        }
    }

    [XmlType(TypeName="LocalizedName",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscLocalizedName
    {
        [XmlElement("Name", typeof(string))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public string _name;

        [XmlIgnore]
        public string Name
        {
            get { return _name; }
            set { _name = value; }
        }

        [XmlElement("Locale", typeof(string))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public string _locale;

        [XmlIgnore]
        public string Locale
        {
            get { return _locale; }
            set { _locale = value; }
        }

        public XscLocalizedName()
        {
        }
    }

    [XmlType(TypeName="FormattedValues",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscFormattedValues
    {
        [XmlElement(ElementName="FormattedValue",Type=typeof(XscFormattedValue),IsNullable=true,Form=XmlSchemaForm.Qualified,Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscFormattedValueCollection _formattedValues;

        [XmlIgnore]
        public XscFormattedValueCollection FormattedValues
        {
            get { return _formattedValues; }
            set { _formattedValues = value; }
        }

        public XscFormattedValues()
        {
        }
    }

    [Serializable]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class XscFormattedValueCollection : ArrayList
    {
        public XscFormattedValue Add(XscFormattedValue obj)
        {
            base.Add(obj);
            return obj;
        }

        public XscFormattedValue Add()
        {
            return Add(new XscFormattedValue());
        }

        public void Insert(int index, XscFormattedValue obj)
        {
            base.Insert(index, obj);
        }

        public void Remove(XscFormattedValue obj)
        {
            base.Remove(obj);
        }

        new public XscFormattedValue this[int index]
        {
            get { return base[index] as XscFormattedValue; }
            set { base[index] = value; }
        }

        public XscFormattedValueCollection()
        {
        }
    }

    [XmlType(TypeName="FormattedValue",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscFormattedValue
    {
        [XmlElement(ElementName="Names",Type=typeof(XscNames),IsNullable=false,Form=XmlSchemaForm.Qualified,Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscNames _names;

        [XmlIgnore]
        public XscNames Names
        {
            get
            {
                if (_names == null) _names = new XscNames();
                return _names;
            }
            set { _names = value; }
        }

        [XmlElement("NameID",typeof(ushort))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ushort _nameId;

        [XmlIgnore]
        public ushort NameId
        {
            get { return _nameId; }
            set { _nameId = value; }
        }

        [XmlElement("Type",typeof(string))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public string _type;

        [XmlIgnore]
        public string Type
        {
            get { return _type; }
            set { _type = value; }
        }

        [XmlElement("FriendlyAdminName",typeof(string))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public string _friendlyAdminName;

        [XmlIgnore]
        public string FriendlyAdminName
        {
            get { return _friendlyAdminName; }
            set { _friendlyAdminName = value; }
        }

        [XmlElement("Formula", typeof(string))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public string _formula;

        [XmlIgnore]
        public string Formula
        {
            get { return _formula.Trim(); }
            set { _formula = value; }
        }

        public XscFormattedValue()
        {
        }
    }

    [XmlType(TypeName="Formula",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscFormula
    {
        [XmlElement("!", typeof(string))]
        public string _cdata;

        [XmlIgnore]
        public string CData
        {
            get { return _cdata; }
            set { _cdata = value; }
        }

        public XscFormula()
        {
        }
    }

    [XmlType(TypeName="RawAttributes",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscRawAttributes
    {
        [XmlElement(ElementName="Attribute",Type=typeof(XscAttribute),IsNullable=false,Form=XmlSchemaForm.Qualified,Namespace=XscDeclarations.SchemaVersion)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public XscRawAttributeCollection _rawAttributes;

        [XmlIgnore]
        public XscRawAttributeCollection RawAttributes
        {
            get
            {
                if (_rawAttributes == null) _rawAttributes = new XscRawAttributeCollection();
                return _rawAttributes;
            }
            set { _rawAttributes = value; }
        }
    }

    [Serializable]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class XscRawAttributeCollection : ArrayList
    {
        public XscAttribute Add(XscAttribute obj)
        {
            base.Add(obj);
            return obj;
        }

        public XscAttribute Add()
        {
            return Add(new XscAttribute());
        }

        public void Insert(int index, XscAttribute obj)
        {
            base.Insert(index, obj);
        }

        public void Remove(XscAttribute obj)
        {
            base.Remove(obj);
        }

        new public XscAttribute this[int index]
        {
            get { return base[index] as XscAttribute; }
            set { base[index] = value; }
        }

        public XscRawAttributeCollection()
        {
        }
    }

    [XmlType(TypeName="Attribute",Namespace=XscDeclarations.SchemaVersion),Serializable]
    public class XscAttribute
    {
        [XmlElement("PUID", typeof(Boolean))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public bool _puid;

        [XmlIgnore]
        public bool Puid
        {
            get { return _puid; }
            set { _puid = value; }
        }

        [XmlElement("Index", typeof(ushort))]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ushort _index;

        [XmlIgnore]
        public ushort Index
        {
            get { return _index; }
            set { _index = value; }
        }

        public XscAttribute()
        {
        }
    }
}