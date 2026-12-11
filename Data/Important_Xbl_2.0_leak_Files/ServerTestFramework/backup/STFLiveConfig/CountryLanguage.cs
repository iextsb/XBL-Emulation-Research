using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Xml;
using ServerTestFramework.Utilities;

namespace ServerTestFramework
{
    /// <summary>
    /// The class is used for Local Agnostic testing
    /// </summary>
    public class CountryLanguage
    {
        public int CultureId { get; set; }
        public int CatalogCultureId { get; set; }
        public byte CountryId { get; set; }
        public ushort LanguageId { get; set; }
        public ushort LiveLanguageId { get; set; }
        public string FriendlyName { get; set; }
        public string LocaleCode { get; set; }

        public CountryLanguage( int cultureId, byte countryId, ushort languageId, ushort liveLanguageId, string friendlyName, string localeCode )
            : this( cultureId, countryId, languageId, liveLanguageId, friendlyName, localeCode, cultureId )
        {
        }

        public CountryLanguage( int cultureId, byte countryId, ushort languageId, ushort liveLanguageId, string friendlyName, string localeCode, int catalogCultureId )
        {
            CultureId = cultureId;
            CatalogCultureId = catalogCultureId;
            CountryId = countryId;
            LanguageId = languageId;
            LiveLanguageId = liveLanguageId;
            FriendlyName = friendlyName;
            LocaleCode = localeCode;
        }

        // 26 + 9
        public static readonly CountryLanguage[] AllLiveCultures = new CountryLanguage[] 
        {
            new CountryLanguage(3079, 5, 3, 3, "German (Austria)", "de-AT"),
            new CountryLanguage(3081, 6, 1, 1, "English (Australia)", "en-AU"),
            new CountryLanguage(2067, 8, 1, 16, "Dutch (Belgium)", "nl-BE"),
            new CountryLanguage(2060, 8, 4, 4, "French (Belgium)", "fr-BE"),
            new CountryLanguage(1046, 13, 9, 9, "Portuguese (Brazil)", "pt-BR"),
            new CountryLanguage(4105, 16, 1, 1, "English (Canada)", "en-CA"),
            new CountryLanguage(3084, 16, 4, 4, "French (Canada)", "fr-CA"),
            new CountryLanguage(2055, 18, 3, 3, "German (Switzerland)", "de-CH"),
            new CountryLanguage(4108, 18, 4, 4, "French (Switzerland)", "fr-CH"),
            new CountryLanguage(13322, 19, 5, 5, "Spanish (Chile)", "es-CL"),
            //new CountryLanguage(2052, 20, 10, 10, "Chinese (PRC)", "zh-CN"),
            new CountryLanguage(9226, 21, 5, 5, "Spanish (Colombia)", "es-CO"),
            new CountryLanguage(1029, 23, 1, 18, "Czech (Czech Republic)", "cs-CZ"),
            new CountryLanguage(1031, 24, 3, 3, "German (Germany)", "de-DE"),
            new CountryLanguage(1030, 25, 1, 13, "Danish (Denmark)", "da-DK"),
            new CountryLanguage(3082, 31, 5, 5, "Spanish (Spain)", "es-ES"),
            new CountryLanguage(1035, 32, 1, 14, "Finnish (Finland)", "fi-FI"),
            new CountryLanguage(1036, 34, 4, 4, "French (France)", "fr-FR"),
            new CountryLanguage(2057, 35, 1, 1, "English (United Kingdom)", "en-GB"),
            new CountryLanguage(1032, 37, 1, 19, "Greek (Greece)", "el-GR"),
            new CountryLanguage(103076, 39, 1, 1, "English (Hong Kong S.A.R.)", "en-HK", 15369),
            new CountryLanguage(3076, 39, 8, 8, "Chinese (Hong Kong S.A.R.)", "zh-HK"),
            new CountryLanguage(1038, 42, 1, 20, "Hungarian (Hungary)", "hu-HU"),
            new CountryLanguage(6153, 44, 1, 1, "English (Ireland)", "en-IE"),
            new CountryLanguage(101081, 46, 1, 1, "English (India)", "en-IN", 16393),
            new CountryLanguage(1040, 50, 6, 6, "Italian (Italy)", "it-IT"),
            new CountryLanguage(1041, 53, 2, 2, "Japanese (Japan)", "ja-JP"),
            new CountryLanguage(1042, 56, 7, 7, "Korean (Korea)", "ko-KR"),
            new CountryLanguage(2058, 71, 5, 5, "Spanish (Mexico)", "es-MX"),
            new CountryLanguage(1043, 74, 1, 16, "Dutch (Netherlands)", "nl-NL"),
            new CountryLanguage(1044, 75, 1, 15, "Norwegian (Norway)", "nb-NO"),
            new CountryLanguage(5129, 76, 1, 1, "English (New Zealand)", "en-NZ"),
            new CountryLanguage(1045, 82, 11, 11, "Polish (Poland)", "pl-PL"),
            new CountryLanguage(2070, 84, 9, 9, "Portuguese (Portugal)", "pt-PT"),
            new CountryLanguage(1049, 88, 12, 12, "Russian (Russian Federation)", "ru-RU"),
            new CountryLanguage(1053, 90, 1, 17, "Swedish (Sweden)", "sv-SE"),
            new CountryLanguage(104100, 91, 1, 1, "English (Singapore)", "en-SG", 18441),
            new CountryLanguage(1028, 101, 8, 8, "Chinese (Taiwan)", "zh-TW"),
            new CountryLanguage(1033, 103, 1, 1, "English (United States)", "en-US"),
            new CountryLanguage(7177, 109, 1, 1, "English (South Africa)", "en-ZA")
        };

        public static int[] GetAllCultureIds()
        {
            List<int> list = new List<int>();
            foreach (CountryLanguage cl in AllLiveCultures)
            {
                list.Add(cl.CultureId);
            }
            return list.ToArray();
        }

        public static byte[] GetAllCountryIds()
        {
            List<byte> list = new List<byte>();
            foreach (CountryLanguage cl in AllLiveCultures)
            {
                if (!list.Contains(cl.CountryId))
                {
                    list.Add(cl.CountryId);
                }
            }
            return list.ToArray();
        }

        public static CountryLanguage GetRandomCountryLanguage()
        {
            ServerTestFramework.Core.Utilities.RandomEx random = new ServerTestFramework.Core.Utilities.RandomEx();
            int index = random.Next(0, AllLiveCultures.Length - 1);

            return AllLiveCultures[index];
        }

        public static string GetLocaleCode(byte countryId, ushort languageId)
        {
            foreach (CountryLanguage cl in AllLiveCultures)
            {
                if (countryId == cl.CountryId && languageId == cl.LanguageId)
                {
                    return cl.LocaleCode;
                }
            }
            return null;
        }

        public static int GetCultureId(byte countryId, ushort languageId)
        {
            return GetCultureId( countryId, languageId, false );
        }

        public static int GetCultureId( byte countryId, ushort languageId, bool getCatalogCulture )
        {
            foreach (CountryLanguage cl in AllLiveCultures)
            {
                if (countryId == cl.CountryId && languageId == cl.LanguageId)
                {
                    if ( getCatalogCulture )
                    {
                        return cl.CatalogCultureId;
                    }
                    else
                    {
                        return cl.CultureId;
                    }
                }
            }
            return 0;
        }

        public static ushort GetFirstLanguageFromCountry(byte countryId)
        {
            foreach (CountryLanguage cl in AllLiveCultures)
            {
                if (countryId == cl.CountryId)
                {
                    return cl.LanguageId;
                }
            }
            return 0;
        }

        public static ushort GetLiveLanguageId(byte countryId, ushort languageId)
        {
            foreach (CountryLanguage cl in AllLiveCultures)
            {
                if (countryId == cl.CountryId && languageId == cl.LanguageId)
                {
                    return cl.LiveLanguageId;
                }
            }
            return 0;
        }
    }
}
