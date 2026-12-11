using System;
using System.Collections.Generic;
using System.Text;

using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public static class XLASTUtility
    {
        public static LocalizedString GetString(XboxLiveSubmissionProject xlast, ushort stringId)
        {
            if (null == xlast)
                throw new ArgumentNullException("xlast");

            foreach (LocalizedString str in xlast.GameConfigProject.LocalizedStrings.LocalizedStringCollection)
            {
                if (str.id == stringId)
                    return str;
            }
            return null;
        }

        public static string GetDefaultStringTranslation(XboxLiveSubmissionProject xlast, ushort stringId)
        {
            if (null == xlast)
                throw new ArgumentNullException("xlast");

            return GetStringTranslation(xlast, stringId, xlast.GameConfigProject.LocalizedStrings.defaultLocale);
        }

        public static string GetDefaultStringTranslation(XboxLiveSubmissionProject xlast, string friendlyName)
        {
            if (null == xlast)
                throw new ArgumentNullException("xlast");

            return GetStringTranslation(xlast, friendlyName, xlast.GameConfigProject.LocalizedStrings.defaultLocale);
        }

        public static string GetStringTranslation(XboxLiveSubmissionProject xlast, ushort stringId, string locale)
        {
            if (null == xlast)
                throw new ArgumentNullException("xlast");

            foreach (LocalizedString str in xlast.GameConfigProject.LocalizedStrings.LocalizedStringCollection)
            {
                if (str.id == stringId)
                {
                    foreach (Translation trans in str.TranslationCollection)
                    {
                        if (String.Compare(trans.locale, locale, true) == 0)
                            return trans.Value;
                    }
                }
            }

            return null;
        }

        public static string GetStringTranslation(XboxLiveSubmissionProject xlast, string friendlyName, string locale)
        {
            if (null == xlast)
                throw new ArgumentNullException("xlast");

            foreach (LocalizedString str in xlast.GameConfigProject.LocalizedStrings.LocalizedStringCollection)
            {
                if (String.Compare(str.friendlyName, friendlyName, true) == 0)
                {
                    foreach (Translation trans in str.TranslationCollection)
                    {
                        if (String.Compare(trans.locale, locale, true) == 0)
                            return trans.Value;
                    }
                }
            }

            return null;
        }
    }
}
