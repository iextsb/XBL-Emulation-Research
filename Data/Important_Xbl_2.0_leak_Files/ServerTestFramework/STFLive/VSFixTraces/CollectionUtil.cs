using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Text;

namespace STF.common.utilities2
{

[ComVisible(false)]
public class CollectionUtil
{
    public static string ToString(ICollection items)
    {
        if (items == null)
        {
            return "<null>";
        }

        StringBuilder sb = new StringBuilder();
        sb.Append("{");
        foreach (Object o in items)
        {
            sb.Append(o.ToString());
            sb.Append(",");
        }
        // pop the last "," off the string, but only if there
        // was at least one element in the collection
        if (items.Count > 0)
        {
            sb.Remove(sb.Length-1, 1);
        }
        sb.Append("}");
        return sb.ToString();
    }

    // note: do not use this method with a type of collection where
    // order is not deterministic. This method considers two collections
    // equal if, when you enumerate through each collection in lockstep,
    // each element of the collection compares equal. This will work fine
    // for objects of type Array, ArrayList, SortedList, Queue, and any
    // other class that implements ICollection where the order is 
    // deterministic in some fashion. For example, you may find that the
    // results of this method are unpredictable when used on Hashtable objects
    public static bool Equals(ICollection items1, ICollection items2)
    {
        // if both are null, then they are considered equal
        if (items1 == null && items2 == null)
        {
            return true;
        }

        // if either one by itself is null, they are not considered equal
        if (items1 == null || items2 == null)
        {
            return false;
        }

        // if they are not the same size, they are not considered equal
        if (items1.Count != items2.Count)
        {
            return false;
        }

        // if each corresponding element does compare equal (according to Object.Equals)
        // note, since we've already checked the length, this loop assumes the lengths
        // are equal
        IEnumerator enum1 = items1.GetEnumerator();
        IEnumerator enum2 = items2.GetEnumerator();
        while (enum1.MoveNext())
        {
            enum2.MoveNext();
            if (!enum1.Current.Equals(enum2.Current))
            {
                return false;
            }
        }

        // if we get here, all the elements matched, so the collections are considered equal
        return true;
    }
}
}


