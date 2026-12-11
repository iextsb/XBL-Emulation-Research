/*
 * This allows us to specify necessary initialization methods that FeApp will call
 * at the end of Application_Startup. To use this mechanism, do the following:
 * 
 * 1:   Define a static method with no parameters that returns void
 * 2:   Add a FrontEndAppInitializationAttribute to the assembly, passing in
 *      the full path of the class that contains the method, the method name,
 *      and the 'rank', which defines the order in which the methods will be called.
 * 
 * That's all you need to do. During Application_Startup, FeApp will find all of these
 * attributes and call them in (ascending) rank order. For an exmpale, look in
 * common\geoinfo\geofence.cs:
 * [assembly: FrontEndAppInitializationAttribute("STF.common.geofence.MSCOMGeoAPIWrapper", "InitControl", 1)]
 * 
 * The advantage of this is that once you do this, anyone in the future that uses your
 * component will just need to use it (probably meaning adding an XLUSE_) and will
 * automatically get the initialization method called.
 * 
 * Obvious places to improve this:
 *  Instead of a simple static void function, we could use an interface or some method of parameter-passing.
 *  Fatal vs. non-fatal errors--all errors are currently considered non-fatal.
 */

using System;
using System.Collections.Generic;
using System.Reflection;

using STF.common.config;
using STF.common.mgmt;


namespace STF.common.service
{

    // Add this attribute to the assembly to make FeApp call your init method.
    // See comment block at top of file for details.
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public class FrontEndAppInitializationAttribute : Attribute
    {
        public Type OwningClass;
        public string MethodName;
        public uint Rank;

        public FrontEndAppInitializationAttribute(Type owningClass, string methodName, uint rank)
        {
            OwningClass = owningClass;
            MethodName = methodName;
            Rank = rank;
        }

        public FrontEndAppInitializationAttribute(Type owningClass, string methodName)
            : this(owningClass, methodName, UInt32.MaxValue) { }
    }

    public class FrontEndAppInitializer
    {
        public void Invoke()
        {
            try
            {
                _methodInfo.Invoke(null, null);
            }
            catch (Exception e)
            {
              Xom.NtEvent(XEvent.Id.FEAPP_INITIALIZATION_METHOD_FAILED,  e,  "Initializer '{0}' failed.", _methodInfo.Name);
            }
        }

        public static List<FrontEndAppInitializer> GetInitializers()
        {
            List<FrontEndAppInitializer> initializers = new List<FrontEndAppInitializer>();

            Assembly assembly = Config.Assembly;
            GetInitializers(initializers, assembly);

            foreach (AssemblyName assemblyName in assembly.GetReferencedAssemblies()) {
                GetInitializers(initializers, Assembly.Load(assemblyName));
            }

            // Sort initializers so we call them in the correct order.
            initializers.Sort(Compare);
            return initializers;
        }

        private static void GetInitializers(List<FrontEndAppInitializer> initializers, Assembly assembly)
        {
            object[] attributes = assembly.GetCustomAttributes(typeof(FrontEndAppInitializationAttribute), false);

            foreach (object attributeObject in attributes)
            {
                FrontEndAppInitializationAttribute attribute = (FrontEndAppInitializationAttribute)attributeObject;
                try
                {
                    MethodInfo initMethodInfo = attribute.OwningClass.GetMethod(attribute.MethodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (initMethodInfo == null)
                    {
                        throw new Exception();
                    }
                    initializers.Add(new FrontEndAppInitializer(initMethodInfo, attribute.Rank));
                }
                catch (Exception e)
                {
                  Xom.NtEvent(
                      XEvent.Id.FEAPP_INITIALIZATION_METHOD_NOT_FOUND, e,
                      "Could not find method '{0}' in type '{1}'",
                      attribute.MethodName, attribute.OwningClass.Name
                  );
                }
            }
        }

        private FrontEndAppInitializer(MethodInfo methodInfo, uint rank)
        {
            _methodInfo = methodInfo;
            _rank = rank;
        }

        private static int Compare(FrontEndAppInitializer lhs, FrontEndAppInitializer rhs)
        {
            return (int)lhs._rank - (int)rhs._rank;
        }

        private readonly MethodInfo _methodInfo;
        private readonly uint _rank;
    }
}
