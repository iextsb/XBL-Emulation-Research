// 
// ExtensionMethods.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Miscellaneous handy extension methods with no where else to live.
// Xbox Online Service
//

using System;

namespace STF.common.utilities2
{

public static class ExtensionMethods
{
    public static string ReplaceControlCharacters(this String str, char replacementChar)
    {
        // Optimized for the "no control character" case

        if (String.IsNullOrEmpty(str))
        {
            return str;
        }

        char[] chars = null;
        for (int i = 0; i < str.Length; i++)
        {
            if (char.IsControl(str[i]))
            {
                if (chars == null)
                {
                    // This is somewhat expensive, avoid until necessary
                    chars = str.ToCharArray();
                }
                chars[i] = replacementChar;
            }
        }
        if (chars != null)
            return new string(chars);
        else
            return str;

    }
}

}
