using System;
using System.Collections;

namespace ServerTestFramework.Utilities
{
    public class StringUtils
    {
        public delegate string MakeDeliminatorSeparatedListStringer(object o);

        /// <summary> Builds a string separated by a deliminator for a list of items.  Uses the specified delegate to convert each object to a string </summary>
        public static string MakeDeliminatorSeparatedList(IEnumerable list, string deliminator, MakeDeliminatorSeparatedListStringer stringer)
        {
            string ret="";
            if (list!=null)
            {
                foreach (object o in list)
                {
                    if (ret.Length>0)
                    {
                        ret+=deliminator;
                    }
                    ret+=stringer(o);
                }
            }

            return ret;
        }

        public static string MakeDeliminatorSeparatedListDefaultStringer(object o)
        {
            if (o==null)
            {
                return "<null>";
            }

            return o.ToString();
        }

        /// <summary>
        /// Builds a string separated by a deliminator for a list of items.  Each element in the list must be usefully convertable to a string.
        /// </summary>
        public static string MakeDeliminatorSeparatedList(IEnumerable list, string deliminator)
        {
            return MakeDeliminatorSeparatedList(list, ", ", MakeDeliminatorSeparatedListDefaultStringer);
        }

        /// <summary>
        /// Builds a string separated by commas for a list of items.  Each element in the list must be usefully convertable to a string.
        /// </summary>
        public static string MakeCommaSeparatedList(IEnumerable list)
        {
            return MakeDeliminatorSeparatedList(list, ", ");
        }
    };
}
