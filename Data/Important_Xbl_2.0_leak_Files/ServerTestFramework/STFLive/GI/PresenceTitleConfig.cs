
using System;
using System.Text;
using System.Collections;

using ServerTestFramework.Database;
using ServerTestFramework.LiveService;

using xonline.common.config;

namespace ServerTestFramework.LiveService.GI
{
	
	public class Translation
	{
		public string Locale;
		public string Value;

		public Translation() : this("en-US")
		{}

		public Translation(string locale)
		{
			Locale = locale;
			Value = "";
		}
	}

	public class LocalizedString
	{
		public uint Id;
		public Translation[] Translations
		{
			get {
				return (Translation[])_Translations.ToArray(typeof(Translation));
			}
		}
		private ArrayList _Translations;

		public LocalizedString()
		{
			_Translations = new ArrayList();
		}

		public void AddTranslation(string locale, string value)
		{
			Translation found = GetTranslation(locale);

			if(null == found)
			{
				found = new Translation(locale);	
				_Translations.Add(found);
			}

			found.Value = value;
		}

		public Translation GetTranslation(string locale)
		{
			Translation returnValue = null;

			foreach(Translation tr in _Translations)
			{
				if(tr.Locale == locale)
				{
					returnValue = tr;
					break;
				}
			}

			return returnValue;
		}
	}

	public class ContextValue : IComparable
	{
		public uint Value;
		public uint StringId;


		public ContextValue()
		{
			Value = 0;
			StringId = 0;
		}

		public ContextValue(uint value, uint stringId)
		{
			Value = value;
			StringId = stringId;
		}

		// From IComparable
		public int CompareTo(object obj)
		{
			if(obj is ContextValue) 
			{
				ContextValue otherValue = (ContextValue)obj;
				return Value.CompareTo(otherValue.Value);
			}

			throw new ArgumentException("object is not a ContextValue");
		}
	}

	public class Context
	{
		public bool IsGameMode;
		public uint Id;
		public uint StringId;

		public ContextValue[] Values
		{
			get {
				return (ContextValue[])_Values.ToArray(typeof(ContextValue));
			}
		}
		private ArrayList _Values;

		public Context()
		{
			_Values = new ArrayList();
		}

		public ContextValue AddContextValue(uint valueId, uint stringId)
		{
			ContextValue contextValue = GetContextValue(valueId);
			if(null == contextValue)
			{
				contextValue = new ContextValue(valueId, stringId);
				_Values.Add(contextValue);
			}
			else
			{
				contextValue.StringId = stringId;
			}

			_Values.Sort();

			return contextValue;
		}

		public ContextValue GetContextValue(uint valueId)
		{
			ContextValue returnValue = null;
			foreach(ContextValue value in _Values)
			{
				if(value.Value == valueId)
				{
					returnValue = value;
					break;
				}
			}

			return returnValue;
		}
	}

	public class PresenceMode : IComparable
	{
		public uint ContextValue;
		public uint StringId;

		public PresenceMode()
		{
			ContextValue = 0;
			StringId = 0;
		}

		public PresenceMode(uint contextValue, uint stringId)
		{
			ContextValue = contextValue;
			StringId = stringId;
		}

		// From IComparable
		public int CompareTo(object obj)
		{
			if(obj is PresenceMode)
			{
				PresenceMode otherMode = (PresenceMode)obj;
				return ContextValue.CompareTo(otherMode.ContextValue);
			}

			throw new ArgumentException("object is not a PresenceMode");
		}

	}

	public class PresenceTitleConfig
	{
		// from npdb.t_settings vc_setting like '%locale%'
		public enum LanguageId  : byte
		{
            // console supported
			EN = 1,
			JA = 2,
			DE = 3,
			FR = 4,
			ES = 5,
			IT = 6,
			KO = 7,
			ZH = 8,
			PT = 9,
            CHS = 10,
            PL = 11,
            RU = 12,

            // live supported
            DA = 13,
            FI = 14,
            NB = 15,
            NL = 16,
            SV = 17,

            // unsupported
            HU = 18,
            CS = 19,
            CZ = 20,
            HK = 21,
            SK = 22

		}
		
		// from npdb.t_countries
		public enum CountryId : byte
		{
			US = 103,
			JP = 53,
			DE = 24,
			FR = 34,	
			ES = 31,
			IT = 50,	
			KR = 56,
            CN = 20,
			TW = 101,
			PT = 84,
            PL = 82,
            RU = 88,

            DK = 25,
            FI = 32,
            NO = 70,
            NL = 74,
            SE = 90,


			
			// Unsupported ATM
            AT = 5,
            AU = 6,
            BE = 8,
            BG = 9,
            BR = 13,
            CA = 16,
            CH = 18,
            CL = 19,
            CO = 21,
            CZ = 23,
            GB = 35,
            GR = 37,
			HK = 39,
            HU = 42,
			IE = 44,
            IN = 46,
            MX = 71, 
            NZ = 76,
            SG = 91,
            SK = 93,
            ZA = 109
		}
		
		public class LocaleSpec
		{
			public byte   LanguageId;
			public byte   CountryId;
			public string Locale;
			public bool   Supported;
			
			public LocaleSpec(byte languageId, byte countryId, string locale) : this(languageId, countryId, locale, false)
			{}
			
			public LocaleSpec(byte languageId, byte countryId, string locale, bool supported) 
			{
				LanguageId = languageId;
				CountryId  = countryId;
				Locale     = locale;
				Supported  = supported;
			}
		}
			
		// from t_settings t_setting like '%valid%' (valid locales)
		public static LocaleSpec[] LocaleTable = new LocaleSpec[]
		{
			new LocaleSpec((byte)LanguageId.DA, (byte)CountryId.DK, "da-DK"),
			new LocaleSpec((byte)LanguageId.DE, (byte)CountryId.AT, "de-AT"),
			new LocaleSpec((byte)LanguageId.DE, (byte)CountryId.CH, "de-CH"),
			new LocaleSpec((byte)LanguageId.DE, (byte)CountryId.DE, "de-DE"),
			new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.AU, "en-AU"),
			new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.CA, "en-CA"),
			new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.GB, "en-GB"),
			new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.HK, "en-HK"),
			new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.IE, "en-IE"),
			new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.NZ, "en-NZ"),
			new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.SG, "en-SG"),
			new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.US, "en-US", true),
			new LocaleSpec((byte)LanguageId.ES, (byte)CountryId.ES, "es-ES", true),
			new LocaleSpec((byte)LanguageId.ES, (byte)CountryId.MX, "es-MX"),
			new LocaleSpec((byte)LanguageId.FI, (byte)CountryId.FI, "fi-FI"),
			new LocaleSpec((byte)LanguageId.FR, (byte)CountryId.BE, "fr-BE"),
			new LocaleSpec((byte)LanguageId.FR, (byte)CountryId.CA, "fr-CA"),
			new LocaleSpec((byte)LanguageId.FR, (byte)CountryId.CH, "fr-CH"),
			new LocaleSpec((byte)LanguageId.FR, (byte)CountryId.FR, "fr-FR", true),
			new LocaleSpec((byte)LanguageId.IT, (byte)CountryId.IT, "it-IT", true),
			new LocaleSpec((byte)LanguageId.JA, (byte)CountryId.JP, "ja-JP", true),
			new LocaleSpec((byte)LanguageId.KO, (byte)CountryId.KR, "ko-KR", true),
			new LocaleSpec((byte)LanguageId.NL, (byte)CountryId.BE, "nl-BE"),
			new LocaleSpec((byte)LanguageId.NL, (byte)CountryId.NL, "nl-NL"),
			new LocaleSpec((byte)LanguageId.NB, (byte)CountryId.NO, "nb-NO"),
			new LocaleSpec((byte)LanguageId.SV, (byte)CountryId.SE, "sv-SE"),
			new LocaleSpec((byte)LanguageId.ZH, (byte)CountryId.HK, "zh-HK"),
			new LocaleSpec((byte)LanguageId.ZH, (byte)CountryId.TW, "zh-TW",  true),
			new LocaleSpec((byte)LanguageId.PT, (byte)CountryId.PT, "pt-PT",  true),
   			new LocaleSpec((byte)LanguageId.ZH, (byte)CountryId.CH, "zh-TW",  true), // zh-CHT converts to zh-TW
            new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.PT, "en-PT"),
            new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.GR, "en-GR"),
            new LocaleSpec((byte)LanguageId.ES, (byte)CountryId.CO, "es-CO"),
            new LocaleSpec((byte)LanguageId.ES, (byte)CountryId.CL, "es-CL"),
            new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.ZA, "en-ZA"),
            new LocaleSpec((byte)LanguageId.EN, (byte)CountryId.IN, "en-IN"),
            new LocaleSpec((byte)LanguageId.PT, (byte)CountryId.BR, "pt-BR"),
            new LocaleSpec((byte)LanguageId.PL, (byte)CountryId.PL, "pl-PL",  true),
            new LocaleSpec((byte)LanguageId.HU, (byte)CountryId.HU, "hu-HU"),
            new LocaleSpec((byte)LanguageId.CS, (byte)CountryId.CZ, "cs-CZ"),
            new LocaleSpec((byte)LanguageId.SK, (byte)CountryId.SK, "sk-SK"),
            new LocaleSpec((byte)LanguageId.RU, (byte)CountryId.RU, "ru-RU",  true)//,
            //new LocaleSpec((byte)LanguageId.CHS, (byte)CountryId.CN, "zh-CHS",  true)
        };

		// Emulate these rows in the database
		public int      TitleId;
		public DateTime Changed;
		public string   DefaultLocale;

		private Hashtable _LocalizedStrings;
		private ArrayList _Contexts;
		private ArrayList _PresenceModes;
		private uint _NextStringGenId;

		public PresenceTitleConfig(int titleId)
		{

			TitleId          = titleId;
			Changed          = DateTime.Now;
			DefaultLocale    = "en-US"; // I believe this is an XLAST assumption as well
			_NextStringGenId  = 1000;
			_LocalizedStrings = new Hashtable();
			_Contexts         = new ArrayList();
			_PresenceModes    = new ArrayList();
		}

		public uint AddDefaultLocalizedString(string strValue)
		{
			return AddLocalizedString(_NextStringGenId++, DefaultLocale, strValue);
		}

		public uint AddDefaultLocalizedString(uint stringId, string strValue)
		{
			return AddLocalizedString(stringId, DefaultLocale, strValue);
		}

		public uint AddLocalizedString(string locale, string strValue)
		{
			return AddLocalizedString(_NextStringGenId++, locale, strValue);
		}

		public uint AddLocalizedString(uint stringId, string locale, string strValue)
		{
			LocalizedString lcs = _LocalizedStrings[stringId] as LocalizedString;
			if(null == lcs)
			{
				lcs = new LocalizedString();
				lcs.Id = stringId;
				_LocalizedStrings[stringId] = lcs;
			}
			lcs.AddTranslation(locale, strValue);

			return stringId;
		}

		public string GetDefaultLocalizedString(uint stringId)
		{
			return GetLocalizedString(stringId, DefaultLocale);
		}

		public string GetLocalizedString(uint stringId, string locale)
		{
			string returnValue = "";
			LocalizedString  lcs = _LocalizedStrings[stringId] as LocalizedString;
			if(null != lcs)
			{
				Translation translation = lcs.GetTranslation(locale);
				if(null != translation)
				{
					returnValue = translation.Value;
				}
			}

			return returnValue;
		}

		public string GetLocalizedStringOrDefault(uint stringId, string locale)
		{
			string returnValue = GetLocalizedString(stringId, locale);
			if(returnValue.Length == 0)
			{
				returnValue = GetDefaultLocalizedString(stringId);
			}
			return returnValue;
		}

		public Translation[] GetLocalizedStrings(uint stringId)
		{
			Translation[] returnValue = null;
			LocalizedString lcs = _LocalizedStrings[stringId] as LocalizedString;
			if(null != lcs)
			{
				returnValue = lcs.Translations;
			}
			return returnValue;
		}

		public Context AddGameMode(uint contextId, uint contextNameStringId)
		{
			return AddContext(true, contextId, contextNameStringId);
		}

		public Context AddContext(uint contextId, uint contextNameStringId)
		{
			return AddContext(false, contextId, contextNameStringId);
		}

		public Context AddContext(bool isGameMode, uint contextId, uint contextNameStringId)
		{
			Context returnValue = GetContext(contextId);
			if(returnValue == null)
			{
				returnValue = new Context();
				returnValue.Id = contextId;
				_Contexts.Add(returnValue);
			}

			returnValue.StringId = contextNameStringId;
			returnValue.IsGameMode = isGameMode;

			return returnValue;
		}

		public Context GetContext(uint contextId)
		{
			Context returnValue = null;

			foreach(Context context in _Contexts)
			{
				if(context.Id == contextId)
				{
					returnValue = context;
				}
			}
			return returnValue;
		}

		public void AddContextValues(uint contextId, uint contextNameStringId, ContextValue[] contextValues)
		{
			Context context = GetContext(contextId);
			if(null == context)
			{
				context = new Context();
				context.Id = contextId;
				_Contexts.Add(context);
			}

			context.StringId = contextNameStringId;

			foreach(ContextValue contextValue in contextValues)
			{
				context.AddContextValue(contextValue.Value, contextValue.StringId);
			}
		}

		public ContextValue AddContextValue(uint contextId, uint contextNameStringId, uint contextValueId, uint contextValueStringId)
		{
			ContextValue returnValue = null;
			Context context = GetContext(contextId);
			if(null == context)
			{
				context = new Context();
				context.Id = contextId;
			}

			context.StringId = contextNameStringId;
			returnValue = context.AddContextValue(contextValueId, contextValueStringId);

			return returnValue;
		}

		public ContextValue GetContextValue(uint contextId, uint contextValue)
		{
			ContextValue returnValue = null;

			Context context = GetContext(contextId);
			if(null != context)
			{
				returnValue = context.GetContextValue(contextValue);
			}

			return returnValue;
		}

		public PresenceMode AddPresenceMode(uint modeValue, uint formatStringId)
		{
			PresenceMode mode = GetPresenceMode(modeValue);
			if(null == mode)
			{
				mode = new PresenceMode(modeValue, formatStringId);
				_PresenceModes.Add(mode);
				_PresenceModes.Sort();
			}
			else
			{
				mode.StringId = formatStringId;
			}

			return mode;
		}

		public string GetPresenceModeFormatString(uint modeValue, string locale)
		{
			string returnValue = "";

			PresenceMode mode = GetPresenceMode(modeValue);
			if(null != mode)
			{
				returnValue = GetLocalizedStringOrDefault(mode.StringId, locale);
			}

			return returnValue;
		}

		public PresenceMode GetPresenceMode(uint modeValue)
		{
			PresenceMode returnValue = null;

			foreach(PresenceMode mode in _PresenceModes)
			{
				if(mode.ContextValue == modeValue)
				{
					returnValue = mode;
					break;
				}
			}

			return returnValue;
		}

		// The xml_config row is built up on request I only store the data elements in memeory
		// for a given set of tests. This accessor is used to build the Xlast file on demand.
		public string BuildXml()
		{
			StringBuilder sb = new StringBuilder(1024);

			sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"no\"?>\n");

			EmitElement(sb, Element.Open, "XboxLiveSubmissionProject", 
					"Version", "1.0",
					"xmlns:xsd", "http://www.w3.org/2001/XMLSchema",
					"xmlns", "http://www.xboxlive.com/xlast"); // default namespace
			{

				EmitElement(sb, Element.Open, "GameConfigProject", 
						"titleId", "0x" + TitleId.ToString("X"));
				{

					// 
					// Emit localized string data
					//
					EmitElement(sb, Element.Open, "LocalizedStrings",
							"defaultLocale", "en-US");
					{
                        foreach (LocaleSpec ls in LocaleTable)
                        {
                            if (ls.Supported)
                                EmitElement(sb, Element.Single, "SupportedLocale", "locale", ls.Locale);
                        }
						foreach(LocalizedString lcs in _LocalizedStrings.Values)
						{
							EmitElement(sb, Element.Open, "LocalizedString",
									"id", lcs.Id);
							foreach(Translation lcst in lcs.Translations)
							{
								EmitElement(sb, Element.Open, "Translation",
										"locale", lcst.Locale);

								sb.Append(lcst.Value);

								EmitElement(sb, Element.Close, "Translation");
							}
							EmitElement(sb, Element.Close, "LocalizedString");
						}
					}
					EmitElement(sb, Element.Close, "LocalizedStrings");

					//
					// Emit GameModes (specialized context)
					//
					EmitElement(sb, Element.Open, "GameModes",
							"defaultValue", 0);

					uint gameModeCount = 0;
					foreach(Context ctx in _Contexts)
					{
						// Skip normal contexts
						if(!ctx.IsGameMode)
						{
							continue;
						}

						if(1 == gameModeCount++)
						{
							throw new UnexpectedTestResultException("Game mode should only be set on a single context container object");
						}

						foreach(ContextValue ctxval in ctx.Values)
						{
							EmitElement(sb, Element.Single, "GameMode",
									"value", ctxval.Value,
									"stringId", ctxval.StringId);
						}
					}
					EmitElement(sb, Element.Close, "GameModes");

					//
					// Emit ContextValues
					//
					EmitElement(sb, Element.Open, "Contexts");
					foreach(Context ctx in _Contexts)
					{
						// Skip game mode contexts
						if(ctx.IsGameMode)
						{
							continue;
						}

						EmitElement(sb, Element.Open, "Context",
								"id", ctx.Id,
								"stringId", ctx.StringId);
						foreach(ContextValue ctxval in ctx.Values)
						{
							EmitElement(sb, Element.Single, "ContextValue",
									"value", ctxval.Value,
									"stringId", ctxval.StringId);
						}
						EmitElement(sb, Element.Close, "Context");
					}
					EmitElement(sb, Element.Close, "Contexts");


					//
					// Emit PresenceModes
					//
					EmitElement(sb, Element.Open, "Presence",
							"defaultPresenceMode", 0);
					foreach(PresenceMode pm in _PresenceModes)
					{
						EmitElement(sb, Element.Single, "PresenceMode", 
								"contextValue", pm.ContextValue,
								"stringId",     pm.StringId);
					}
					EmitElement(sb, Element.Close, "Presence");
				}
				EmitElement(sb, Element.Close, "GameConfigProject");
			}
			EmitElement(sb, Element.Close, "XboxLiveSubmissionProject");

			return sb.ToString();
		}

		public void WriteToDatabase(bool overwrite)
		{
			NpdbUtility npdb = new NpdbUtility();
			npdb.ConnectToServer();

			GameConfigRow gameConfig = null;
			if(overwrite || HResult.S_OK != npdb.GetGameConfig((uint)TitleId, out gameConfig))
			{
				string xmlData = BuildXml();
				npdb.SaveGameConfig((uint)TitleId, xmlData, "TEST-AUTOGEN");
			}
		}

		//------------------------------------------------------------------------------
		// Internal types and methods
		//
		enum Element
		{
			Open,
			Close,
			Single
		}

		void EmitElement(StringBuilder sb, Element eltype, string name, params object[] args)
		{

			if(eltype == Element.Close)
			{
				sb.Append("</");
			}
			else
			{
				sb.Append("<");
			}

			sb.Append(name);

			if(1 == (args.Length & 1))
			{
				throw new ArgumentException("Args to EmitElement must contain an even number of name/value pairs");
			}

			for(int i = 0; i < args.Length; i += 2)
			{
				sb.Append(" ");
				sb.Append(args[i]);
				sb.Append("=\"");
				sb.Append(args[i+1]);
				sb.Append("\"");
			}

			if(eltype == Element.Single)
			{
				sb.Append(" />\n");
			}
			else if(eltype == Element.Close) 
			{
				sb.Append(">\n");
			}
			else if(eltype == Element.Open)
			{
				sb.Append(">");
			}
		}

	}
}


