// 
// StringProt.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// String Service Protocol Definitions
// Xbox Online Service
// 
// Author: masonb
//

using System;
using xonline.common.service;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.StringProxy)]


namespace xonline.common.protocol 
{    
    //
    // String definitions
    //
    public class StringDefs
    {
        public const uint MAX_STRINGSVR_STRING_LEN                    = 512; // characters
    };
    
    //
    // Structure representing a request to look up a string from the String Service.  If
    //  the string exists, but not in the requested language, the string for the default 
    //  language will be returned.
    //  
    public class StringLookupRequest : XRLObject2
    {
        public uint             dwTitleID;
        public ushort           wLanguage;
        public ushort           wNumStrings;

        [WireInfo(SizeParam="wNumStrings")]
        public uint[]           rgdwStringIDs;

        public override string Xrl
        {
            get
            {
                return "/msgserver/getstring.ashx";
            }
        }
    };

    public class StringLookup2Request : XRLObject2
    {
        public uint             dwTitleID;
        public ushort           wNumStrings;
        public ushort           wLocaleLen;

        [WireInfo(SizeParam="wLocaleLen")]
        public string           szLocale;

        [WireInfo(SizeParam="wNumStrings")]
        public uint[]           rgdwStringIDs;

        public override string Xrl
        {
            get
            {
                return "/msgserver/getstring2.ashx";
            }
        }
    };

    public class StringData : WireData
    {
        public ushort           wStringSize;

        [WireInfo(SizeParam="wStringSize")]
        public string           szString;
    };

    public class StringLookupResponse : XRLObject2
    {
        public ushort           wNumStrings;
      
        [WireInfo(SizeParam="wNumStrings")]
        public StringData[]     rgStringData;
    };

    //
    // Structure representing a string in a single language.
    //  
    public class LanguageString : WireData
    {
        public ushort           wLanguage;
        public ushort           wStringSize;

        [WireInfo(SizeParam="wStringSize")]
        public string           szString;
    }

    public class LocaleString : WireData
    {
        public ushort           wLocaleLen;
        public ushort           wStringSize;

        [WireInfo(SizeParam="wLocaleLen")]
        public string           szLocale;
        
        [WireInfo(SizeParam="wStringSize")]
        public string           szString;
    }

    //
    // Structure representing a request to add a new string to the String Service.  Strings
    //  are specified in one or more languages with one language being chosen as the default
    //  language to return if a string is requested in an unknown language.
    //  
    public class StringAddRequest : XRLObject2
    {
        public uint             dwTitleID;
        public uint             dwStringID;         // Use 0xFFFFFFFF to have the service pick an available ID
        public DateTime         dtExpire;
        public ushort           wDefaultLanguage;
        public byte             cLangStrings;
        public bool             fVetText;

        [WireInfo(SizeParam="cLangStrings")]
        public LanguageString[] rgLangStrings;

        public override string Xrl
        {
            get
            {
                return "/msgserver/addstring.ashx";
            }
        }
    };

    public class StringAddResponse : XRLObject2
    {
        public uint             dwStringID;
    };

    public class StringAdd2Request : XRLObject2
    {
        public uint             dwTitleID;
        public uint             dwStringID;         // Use 0xFFFFFFFF to have the service pick an available ID
        public DateTime         dtExpire;
        public ushort           wLocaleLen;
        public byte             cLocaleStrings;
        public bool             fVetText;

        [WireInfo(SizeParam="wLocaleLen")]
        public string           szDefaultLocale;
        
        [WireInfo(SizeParam="cLocaleStrings")]
        public LocaleString[]   rgLocaleStrings;

        public override string Xrl
        {
            get
            {
                return "/msgserver/addstring2.ashx";
            }
        }
    };

    public class StringAdd2Response : XRLObject2
    {
        public uint             dwStringID;
        public ushort           wNumStrings;

        [WireInfo(SizeParam="wNumStrings")]
        public uint[]           rghrString;
    };


    //
    // Structure representing a request to vet a particular string for profanity.
    //  
    public class StringVetRequest : XRLObject2
    {
        public uint             dwTitleID;
        public ushort           wLanguage;
        public ushort           wNumStrings;
      
        [WireInfo(SizeParam="wNumStrings")]
        public StringData[]     rgStringData;

        public override string Xrl
        {
            get
            {
                return "/msgserver/vetstring.ashx";
            }
        }
    };

    public class StringVet2Request : XRLObject2
    {
        public uint             dwTitleID;
        public uint             dwFlags;
        public ushort           wLocaleLen;
        public ushort           wNumStrings;
      
        [WireInfo(SizeParam="wLocaleLen")]
        public string           szLocale;
        
        [WireInfo(SizeParam="wNumStrings")]
        public StringData[]     rgStringData;

        public override string Xrl
        {
            get
            {
                return "/msgserver/vetstring2.ashx";
            }
        }
    };
    
    public class StringVetResponse : XRLObject2
    {
        public ushort           wNumStrings;

        [WireInfo(SizeParam="wNumStrings")]
        public uint[]           rghrString;
    };

    //
    // Structure representing a request to look-up the text representation of a title ID.
    //  
    // NOTE: StringLookupResponse is used to respond
    //
    public class V1TitleIDRequest : XRLObject2
    {
        public ushort           wType; // type=1 for title id lookups, 0 was used for message lookups
        public ushort           wLanguage;
        public ushort           wNumTitles;

        [WireInfo(SizeParam="wNumTitles")]
        public uint[]           rgdwTitleIDs;

        public override string Xrl
        {
            get
            {
                return "/msgserver/msgserver.ashx";
            }
        }
    };

    public class StringLogRequest : XRLObject2
    {
        public ushort          logLinesLength;
      
        [WireInfo(SizeParam="logLinesLength")]
        public string          logLines;
        
        public override string Xrl
        {
            get
            {
                return "/msgserver/logstring.ashx";
            }
        }
    };    
}


