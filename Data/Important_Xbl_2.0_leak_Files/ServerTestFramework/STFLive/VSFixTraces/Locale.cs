/*
 * Locale.cs
 *
 * Supports locales
 *
 * Copyright (c) Microsoft Corporation. All Rights Reserved.
 *
 * Author: Ben Zotto (benzotto)
 */

using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using STF.common.config;
using STF.common.service;

namespace STF.common.utilities
{
    public class Locale
    {

        private static string[] _validLocales = null;

        //
        // Get's a valid LCID from a real/fake LCID
        //
        public static int GetValidLCID(int LCID)
        {
            // Since LCIDs are short values, the max value would be 65535.  Fake LCIDs, then, will be based on real LCIDs plus multiples of 100000.
            // to get a real LCID from a dummy lcid, simply remove all multiples of 100000.
            LCID %= 100000;

            try
            {
                CultureInfo ci = new CultureInfo(LCID);
            }
            catch
            {
                throw new Exception("Locale.GetValidLCID: provided LCID does not map to a real LCID");
            }

            return LCID;
        }

        //
        // Get's a valid LCID from a locale
        //
        public static int GetLcidFromLocaleCode(string localeCode)
        {
            int lcid;
            try
            {
                CultureInfo ci = new CultureInfo(localeCode);
                lcid = ci.LCID;
            }
            catch
            {
                throw new Exception("Locale.GetLcidFromLocaleCode: provided locale does is not valid");
            }

            return lcid;
        }

        //
        // Default locale for a country
        //
        public static string DefaultByCountry(string countryCode)
        {
            string setting = "locale_" + countryCode;
            string locale = Config.GetSetting(setting).Trim();

            if (locale == null || locale == String.Empty)
            {
                throw new Exception("Locale.DefaultLocale: could not find default mapping in config file locale section for " + countryCode );
            }

            return locale;
        }

        public static string DefaultByLanguage(uint language)
        {
            string setting = "locale_language" + language;
            string val = Config.GetSetting(setting).Trim();

            if (val == null || val == String.Empty)
            {
                throw new Exception("Locale.DefaultByLanguage: could not find default language" + language + " mapping in config file locale section" );
            }

            return val;
        }

        public static string NeutralCultureFromLanguage(uint language)
        {
            string setting = "locale_language" + language;
            string val = Config.GetSetting(setting).Trim();

            if (val == null || val == String.Empty)
            {
                throw new Exception("Locale.NeutralCultureFromLanguage: could not find default language" + language + " mapping in config file locale section" );
            }

            return val.Substring(0, 2);
        }

        //
        // Determine if a given locale is considered a valid locale by the service
        //
        public static bool IsValidLocale(string candidate)
        {
            if (_validLocales == null)
            {
                string val = Config.GetSetting(Setting.locale_validLocales);
                if (val == null || val == String.Empty)
                {
                    throw new Exception("A ValidLocales setting is required in the config database");
                }

                string[] vals = val.Split(new char[] { ';', ',' });

                for (int i = 0; i < vals.Length; i++)
                {
                    vals[i] = vals[i].Trim().ToUpper();
                }

                Array.Sort(vals);

                _validLocales = vals;
            }

            if (Array.BinarySearch(_validLocales, candidate.ToUpper()) >= 0)
            {
                return true;
            }

            return false;
        }


        public static string BuildLocale(uint language, string countryCode)
        {
            Debug.Assert(countryCode != null);
            Debug.Assert(countryCode.Length == 2);

            return( NeutralCultureFromLanguage(language) + "-" + countryCode );
        }

        // BuildValidLocaleList
        // Build a list of valid locales sorted by priority based on two
        // languages and a country.
        public static string[] BuildValidLocaleList(uint language1, uint language2, string countryCode)
        {
            string     candidate;
            ArrayList  list = new ArrayList(3);

            if(language1 != 0)
            {
                // Try to patch together a valid locale from language + country
                candidate = BuildLocale(language1, countryCode);
                if(IsValidLocale(candidate))
                {
                    list.Add(candidate);
                }

                // Also get the raw language to locale mapping regardless of country
                candidate = LocaleFromv1LanguageId((ushort)language1);

                if(IsValidLocale(candidate))
                {
                    list.Add(candidate);
                }
            }

            if((language1 != language2) && (language2 != 0))
            {
                // We only need to evaluate language2 if it's different from
                // language1
                candidate = BuildLocale(language2, countryCode);

                if (IsValidLocale(candidate))
                {
                    list.Add(candidate);
                }

                // Also get the raw language to locale mapping regardless of country
                candidate = LocaleFromv1LanguageId((ushort)language2);

                if(IsValidLocale(candidate))
                {
                    list.Add(candidate);
                }
            }

            if (CountryDictionary.CountryId(countryCode) != 0)
            {
                // Try Country's default language
                candidate = DefaultByCountry(countryCode);

                if (IsValidLocale(candidate))
                {
                    list.Add(candidate);
                }
            }

            if(list.Count == 0)
            {
                throw new Exception(string.Format(
                    "Locale.BuildValidLocale: Cannot build a valid locale from "+
                    "languages {0} or {1} and country {2}! Bad country?",
                    language1.ToString(), language2.ToString(), countryCode));
            }

            return (string[])list.ToArray(typeof(string));
        }

        public static string BuildValidLocale(uint language, string countryCode)
        {
            return BuildValidLocaleList(language, language, countryCode)[0];
        }

        // From xbox.x, used by the String server and Messaging widget
        public enum v1LanguageID : ushort
        {
            unknown             = 0,
            english             = 1,
            japanese            = 2,
            german              = 3,
            french              = 4,
            spanish             = 5,
            italian             = 6,
            korean              = 7,
            chinese_traditional = 8,
            portuguese          = 9,
            chinese_simplified  = 10,
            polish              = 11,
            russian             = 12,
        };

        public static string LocaleFromv1LanguageId( ushort languageId )
        {
            string locale = "default";

            switch ((v1LanguageID)languageId)
            {
                case v1LanguageID.unknown:       locale = "default"; break;
                case v1LanguageID.english:       locale = "en-US"; break;
                case v1LanguageID.japanese:      locale = "ja-JP"; break;
                case v1LanguageID.german:        locale = "de-DE"; break;
                case v1LanguageID.french:        locale = "fr-FR"; break;
                case v1LanguageID.spanish:       locale = "es-ES"; break;
                case v1LanguageID.italian:       locale = "it-IT"; break;
                case v1LanguageID.korean:        locale = "ko-KR"; break;
                case v1LanguageID.chinese_traditional: locale = "zh-TW"; break;
                case v1LanguageID.portuguese:    locale = "pt-PT"; break;
                case v1LanguageID.chinese_simplified:  locale = "zh-CN"; break;
                case v1LanguageID.polish:        locale = "pl-PL"; break;
                case v1LanguageID.russian:       locale = "ru-RU"; break;
            }

            return locale;
        }

        public static ushort v1LanguageIdFromLocale( string locale )
        {
            v1LanguageID languageId = v1LanguageID.unknown;

            switch (locale)
            {
                case "default": languageId = v1LanguageID.unknown; break;
                case "en-US": languageId = v1LanguageID.english; break;
                case "en-AE": languageId = v1LanguageID.english; break;
                case "en-ZA": languageId = v1LanguageID.english; break;
                case "ja-JP": languageId = v1LanguageID.japanese; break;
                case "de-DE": languageId = v1LanguageID.german; break;
                case "fr-FR": languageId = v1LanguageID.french; break;
                case "es-CL": languageId = v1LanguageID.spanish; break;
                case "es-CO": languageId = v1LanguageID.spanish; break;
                case "es-ES": languageId = v1LanguageID.spanish; break;
                case "it-IT": languageId = v1LanguageID.italian; break;
                case "ko-KR": languageId = v1LanguageID.korean; break;
                case "zh-CHT": languageId = v1LanguageID.chinese_traditional; break;
                case "zh-TW": languageId = v1LanguageID.chinese_traditional; break;
                case "pt-BR": languageId = v1LanguageID.portuguese; break;
                case "pt-PT": languageId = v1LanguageID.portuguese; break;
                case "zh-CHS": languageId = v1LanguageID.chinese_simplified; break;
                case "zh-CN": languageId = v1LanguageID.chinese_simplified; break;
                case "pl-PL": languageId = v1LanguageID.polish; break;
                case "ru-RU": languageId = v1LanguageID.russian; break;
            }

            return (ushort)languageId;
        }

        public static uint CountryCodeFromv1LanguageId(ushort languageId)
        {
            uint countryCode = XOn.XONLINE_COUNTRY_UNITED_STATES;

            switch ((v1LanguageID)languageId)
            {
                case v1LanguageID.english: countryCode = XOn.XONLINE_COUNTRY_UNITED_STATES; break;
                case v1LanguageID.japanese: countryCode = XOn.XONLINE_COUNTRY_JAPAN; break;
                case v1LanguageID.german: countryCode = XOn.XONLINE_COUNTRY_GERMANY; break;
                case v1LanguageID.french: countryCode = XOn.XONLINE_COUNTRY_FRANCE; break;
                case v1LanguageID.spanish: countryCode = XOn.XONLINE_COUNTRY_SPAIN; break;
                case v1LanguageID.italian: countryCode = XOn.XONLINE_COUNTRY_ITALY; break;
                case v1LanguageID.korean: countryCode = XOn.XONLINE_COUNTRY_KOREA; break;
                case v1LanguageID.chinese_traditional: countryCode = XOn.XONLINE_COUNTRY_TAIWAN; break;
                case v1LanguageID.portuguese: countryCode = XOn.XONLINE_COUNTRY_PORTUGAL; break;
                case v1LanguageID.chinese_simplified: countryCode = XOn.XONLINE_COUNTRY_CHINA; break;
                case v1LanguageID.polish: countryCode = XOn.XONLINE_COUNTRY_POLAND; break;
                case v1LanguageID.russian: countryCode = XOn.XONLINE_COUNTRY_RUSSIAN_FEDERATION; break;
            }

            return countryCode;
        }
    }
}



