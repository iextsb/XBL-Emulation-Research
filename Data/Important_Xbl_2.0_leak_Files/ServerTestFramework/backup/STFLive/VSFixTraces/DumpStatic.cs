// The DumpStatic xmgmt command will all static members of a type. This can be especially
// useful for singletons and cached information--you can get at the data without
// breaking into a debugger. All Front doors have it automatically.
//
// For each static member, we attempt to print it in a meaningful way. To do this, we look for
// an implementation of IXmgmtDumpStaticFormatter that can handle the object. Two special-cases
// of this are the DumpStaticToStringXmgmtFormatter and the ToStringXmgmtFormatter.
//
// DumpStaticToStringXmgmtFormatter sees if the object passed in implements IXmgmtDumpStaticToString
// and if so will call DumpStaticToString on that object. This allows us to implement a special
// ToString-style function just for this purpose. This is useful in cases where ToString is used
// for something else and doesn't have the information we want.
//
// ToStringXmgmtFormatter will work on anything, since all objects have a ToString function.
//
// If neither ToString nor IXmgmtDumpStaticToString work well for an type (like Hashtable),
// you can still get good information by providing an implementation of IXmgmtDumpStaticFormatter
// that handles that specific type, and then putting it in the correct place in
// XmgmtDumpStaticFormatterFactory.
//
// I considered using ICustomFormatter and IFormatProvider, but they seem a bit heavy-handed
// for this particular purpose. If we find that richer formatting are desirable, we should
// consider that solution.


using System;
using System.Text;
using System.Reflection;
using System.Collections;

using STF.common.service;
using STF.common.utilities2;
using STF.common.mgmt;


[assembly: FrontEndAppInitialization(typeof(STF.common.service.DumpStaticMgmt), "Init")]

namespace STF.common.service
{
    // Handles the xmgmt command registration and handling. Note that the Init function is
    // called via the FrontEndAppInitialization infrastructure.
    internal static class DumpStaticMgmt
    {
        private static void Init()
        {
            XomControl.ControlRequestEvent += new XomControl.ControlRequestEventHandler(DumpStaticMgmt.OnControlRequest);
        }

        private static void OnControlRequest(object sender, ControlRequestEventArgs args)
        {
            switch (args.Command.ToLower())
            {
                case "help":
                case "h":
                    XomControlConnection.SendMessage(
                        "DumpStatic help:\r\n" +
                        "  DumpStatic fully_qualified_type_name <optional field name> will dump all static members of the specified type,\r\n" +
                        "  or just the specifed field name.\r\n" +
                        "  example: DumpStatic STF.common.config.Config prints a heap-load of information.\r\n" +
                        "  example: DumpStatic STF.common.config.Config _rwLockTimeout only prints the lock timeout value.\r\n"
                        , args.RequestId);
                    args.Handled = true;
                    break;

                case "dumpstatic":
                    XomControlConnection.SendMessage(ProcessDumpStatic(args), args.RequestId);
                    args.Handled = true;
                    break;
            }
        }

        private static string ProcessDumpStatic(ControlRequestEventArgs args)
        {
            if (args.CommandArgs.Length != 1 && args.CommandArgs.Length != 2)
            {
                throw new ArgumentException(String.Format("args.CommandArgs.Length is {0} but must be 1 or 2.", args.CommandArgs.Length), "args");
            }

            return DumpStaticImpl.DumpStatic(args.CommandArgs[0], args.CommandArgs.Length == 2 ? args.CommandArgs[1] : null);
        }
    }

    // Side interface you can implement if for whatever reason ToString isn't a good idea
    // for your type. Otherwise use ToString.
    internal interface IXmgmtDumpStaticToString
    {
        string DumpStaticToString();
    }

    // Want rich formatting for an object type that we don't own (like .NET objects)? Implement this.
    // NOTE--these must be stateless!
    // Also, don't forget to add your implementation to XmgmtDumpStaticFormatterFactory.
    internal interface IXmgmtDumpStaticFormatter
    {
        // Returns true if the formatter can format the object passed in.
        bool CanFormat(object o);

        // Formats the object passed in.
        string Format(object o);
    }

    // Holds a cache of all available formatters. Call GetFormatter to get the appropropriate
    // formatter for a given object.
    internal static class XmgmtDumpStaticFormatterFactory
    {
        public static IXmgmtDumpStaticFormatter GetFormatter(object o)
        {
            return Array.Find(s_formatters, delegate(IXmgmtDumpStaticFormatter formatter) { return formatter.CanFormat(o); });
        }

        private static readonly IXmgmtDumpStaticFormatter[] s_formatters = new IXmgmtDumpStaticFormatter[]
            {
                new DumpStaticToStringXmgmtFormatter(),
                new HashtableXmgmtFormatter(),
                new EnumerableXmgmtFormatter(),
                new ToStringXmgmtFormatter(),
            };
    }

    // Simple formatter that uses IXmgmtDumpStaticToString.
    internal sealed class DumpStaticToStringXmgmtFormatter : IXmgmtDumpStaticFormatter
    {
        public bool CanFormat(object o)
        {
            return o is IXmgmtDumpStaticToString;
        }

        public string Format(object o)
        {
            return (o as IXmgmtDumpStaticToString).DumpStaticToString();
        }
    }

    // For IEnumerables, we want to be able to print the individual elements.
    internal sealed class EnumerableXmgmtFormatter : IXmgmtDumpStaticFormatter
    {
        public bool CanFormat(object o)
        {
            // Strings are enumerable, but that's just silly.
            return o is IEnumerable && !(o is string);
        }

        public string Format(object o)
        {
            return EnumerableFormatter.FormatEnumerable(o as IEnumerable);
        }
    }

    // If all else fails, there's always ToString.
    internal sealed class ToStringXmgmtFormatter : IXmgmtDumpStaticFormatter
    {
        public bool CanFormat(object o)
        {
            return true;
        }

        public string Format(object o)
        {
            return o.ToString();
        }
    }

    // Hashtables don't print nicely, even with the EnumerableFormatter, so
    // here's a custom formatter for them.
    // Note--we always use ToString for the Key and Value of each element.
    // We could change this to get another IXmgmtDumpStaticFormatter for
    // each of them, which would allow us to do more sophisticated formatting
    // per element.
    internal sealed class HashtableXmgmtFormatter : IXmgmtDumpStaticFormatter
    {
        public bool CanFormat(object o)
        {
            return o is Hashtable;
        }

        public string Format(object o)
        {
            StringBuilder sb = new StringBuilder();
            Hashtable ht = o as Hashtable;

            sb.AppendLine();
            foreach (DictionaryEntry entry in ht)
            {
                sb.AppendLine(String.Format("    {0} : {1}", entry.Key, entry.Value));
            }

            return sb.ToString();
        }
    }

    // Core implementation of the DumpStatic function.
    static class DumpStaticImpl
    {
        // Builds a pretty-print string of all the static members of the class whose name is passed in.
        public static string DumpStatic(string className, string fieldName)
        {
            StringBuilder sb = new StringBuilder();

            // Find the class in this assembly
            Type classToDump = Type.GetType(className, false);
            if (classToDump == null)
            {
                sb.AppendLine(String.Format("Could not find class '{0}'.", className));
                return sb.ToString();
            }

            sb.AppendLine(String.Format("Class {0}:", className));

            // Get the relevent fields and print them.
            sb.Append(DumpStaticFields(GetStaticFields(classToDump, fieldName)));

            return sb.ToString();
        }

        // Gets the fields requested. null for fieldName means all, which is why we return
        // them as an array.
        private  const BindingFlags GETFIELD_FLAGS = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.FlattenHierarchy;
        private static FieldInfo[] GetStaticFields(Type type, string fieldName)
        {
            if (fieldName == null)
            {
                return type.GetFields(GETFIELD_FLAGS);
            }
            else
            {
                FieldInfo field = type.GetField(fieldName, GETFIELD_FLAGS);
                if (field != null)
                {
                    return new FieldInfo[] { field };
                }
                else
                {
                    return new FieldInfo[0];
                }
            }
        }

        // Walk through a bunch of fields, printing each one in turn.
        private static string DumpStaticFields(FieldInfo[] fields)
        {
            StringBuilder sb = new StringBuilder();
            foreach (FieldInfo field in fields)
            {
                sb.AppendLine(DumpStaticField(field));
            }

           return sb.ToString();
        }

        // Actually print the field as a line.
        private static string DumpStaticField(FieldInfo field)
        {
            string type = field.FieldType.ToString();
            string name = field.Name;
            object value = SafeGetValue(field);

            return String.Format("  +{0} {1} = {2}", type, name, FormatValue(value));
        }

        // Uses the IXmgmtDumpStaticFormatter infrastructure described above to
        // attempt a decent print-out of the object passed in.
        private static string FormatValue(object o)
        {
            IXmgmtDumpStaticFormatter formatter = XmgmtDumpStaticFormatterFactory.GetFormatter(o);
            return formatter.Format(o);
        }

        // I found that some of the fields we go through can't be evaluated.
        // It's important that we get the information we can and print it so
        // I swallow all exceptions here.
        private static object SafeGetValue(FieldInfo field)
        {
            object value = null;
            try
            {
                value = field.GetValue(null) ?? "null";
            }
            catch (Exception e)
            {
                value = e.GetType().ToString();
            }
            return value;
        }
    }
}
