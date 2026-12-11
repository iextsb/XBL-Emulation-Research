//
// This class handles formatting for anything that implements IEnumerable.
// You can use it like any other formatter and format string, but the easiest way will 
// generally be to use the static wrapper:
//
// List<int> ilist = new List<int>();
// AddStuffToList(ilist);
// string allitems = EnumerableFormatter.FormatEnumerable(ilist);
//
// If you want to pass a formatting string to each item in the list to format it, you can 
// do this:
// string allitems = EnumerableFormatter.FormatEnumerable(ilist, "format");
//
// So the following code:
// int[] ints = new int[] {1, 2, 10, 20};
// Console.WriteLine(EnumerableFormatter.FormatEnumerable(ints));
// Console.WriteLine(EnumerableFormatter.FormatEnumerable(ints, "X"));
//
// prints:
// [1, 2, 10, 20]
// [1, 2, A, 14]
//
// The same can be accomplished with this:
// Console.WriteLine(String.Format(EnumerableFormatter.Instance, "{0:ef}", ints));
// Console.WriteLine(String.Format(EnumerableFormatter.Instance, "{0:efX}", ints));
//
// For a simple formatting job like this, the static wrapper is probably preferred. For a 
// more complex thing, perhaps not.
// 

using System;
using System.Collections;
using System.Text;

namespace STF.common.utilities2
{
    public class EnumerableFormatter: ICustomFormatter, IFormatProvider
    {
        public static EnumerableFormatter Instance
        {
            get { return _instance; }
        }

        public static string FormatEnumerable(IEnumerable enumerable)
        {
            return FormatEnumerable(enumerable, String.Empty);
        }

        public static string FormatEnumerable(IEnumerable enumerable, string format)
        {
            string wholeFormat = String.Format(COMPLETE_FORMAT, FORMAT_PREFIX, format);
            return String.Format(Instance, wholeFormat, enumerable);
        }

        public object GetFormat(Type argType)
        {
            if (argType == typeof(ICustomFormatter))
            {
                return this;
            }
            else
            {
                return null;
            }
        }

        public string Format(string formatString, object argToBeFormatted, IFormatProvider nextProvider)
        {
            if (!CanHandleFormatRequest(formatString, argToBeFormatted))
            {
                return PassThroughFormat(formatString, argToBeFormatted, nextProvider);
            }

            IEnumerable args = (IEnumerable) argToBeFormatted;
            string passThroughFormat = GetPassThroughFormat(formatString);

            StringBuilder sb = new StringBuilder();
            sb.Append(BEGINNING_WRAPPER);

            bool firstItem = true;
            foreach (object o in args)
            {
                if (!firstItem)
                {
                    sb.Append(DELIMITTER);
                }
                firstItem = false;
                sb.Append(String.Format(passThroughFormat, o));
            }

            if (firstItem)
            {
                sb.Append(EMPTY);
            }

            sb.Append(ENDING_WRAPPER);
            return sb.ToString();
        }

        private static bool CanHandleFormatRequest(string formatString, object argToBeFormatted)
        {
            return !String.IsNullOrEmpty(formatString) && formatString.StartsWith(FORMAT_PREFIX) && argToBeFormatted is IEnumerable;
        }

        private static string PassThroughFormat(string formatString, object argToBeFormatted, IFormatProvider nextProvider)
        {
            if (argToBeFormatted is IFormattable)
            {
                return ((IFormattable) argToBeFormatted).ToString(formatString, nextProvider);
            }
            else
            {
                return argToBeFormatted.ToString();
            }
        }

        private static string GetPassThroughFormat(string wholeFormat)
        {
            string format = wholeFormat.Substring(FORMAT_PREFIX.Length);
            if (String.IsNullOrEmpty(format))
            {
                return SINGLE_ITEM_FORMAT;
            }
            else
            {
                return String.Format(SINGLE_ITEM_PASSTHROUGH_FORMAT, format);
            }
        }

        public const string FORMAT_PREFIX = "ef";
        private const string SINGLE_ITEM_FORMAT = "{0}";
        private const string SINGLE_ITEM_PASSTHROUGH_FORMAT = "{{0:{0}}}";
        private const string BEGINNING_WRAPPER = "[";
        private const string ENDING_WRAPPER = "]";
        private const string DELIMITTER = ", ";
        private const string EMPTY = "empty";
        private const string COMPLETE_FORMAT = "{{0:{0}{1}}}";

        private static EnumerableFormatter _instance = new EnumerableFormatter();
    }
}
