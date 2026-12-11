//The core RandomEx + some live-specific functions.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace ServerTestFramework.Utilities
{
    public class ReflectionUtils
    {
        /// <summary>
        /// Uses the information passed in to build a list of all the types derived 
        /// from the baseType within a specific assembly
        /// </summary>
        /// <param name="list">The list to add the Types to.</param>
        /// <param name="asm">The assembly to search through.</param>
        /// <param name="baseType">The base type you want derived types from.</param>
        public static void GetDerivedTypes ( List<Type> list, Assembly asm, Type baseType )
        {
            Type[] asm_types = null;

            try
            {
                asm_types = asm.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                asm_types = e.Types;

                foreach (Exception exc in e.LoaderExceptions)
                {
                    if (exc != null)
                    {
                        if (exc is TypeLoadException)
                        {
                            TypeLoadException tle = (TypeLoadException) exc;
                            CoreGlobal.RO.Debug("GetDerivedTypes:: Unable to load type: {0}: {1}", tle.TypeName, exc.Message);
                        }
                    }
                }
            }

            foreach (Type currentType in asm_types)
            {
                if (currentType != null && ! currentType.Equals(baseType) && 
                    baseType.IsAssignableFrom(currentType))
                {
                    list.Add(currentType);
                }
            }
        }

        /// <summary>
        /// Finds all types derived from baseType within the specified assembly.
        /// </summary>
        /// <param name="asm">The assembly to search through.</param>
        /// <param name="baseType">The base type you want derived types from.</param>
        /// <returns>A list of the types.</returns>
        public static List<Type> GetDerivedTypes ( Assembly asm, Type baseType )
        {
            List<Type> derivedList = new List<Type>();

            GetDerivedTypes(derivedList, asm, baseType);

            return derivedList;
        }

        /// <summary>
        /// Finds all typed derived from baseType in *ALL* assemblies
        /// </summary>
        /// <param name="baseType">The base type you want derived types from.</param>
        /// <returns>A list of the types.</returns>
        public static List<Type> GetDerivedTypes ( Type baseType )
        {
            List<Type> derivedList = new List<Type>();
            Assembly[] allAsm = AppDomain.CurrentDomain.GetAssemblies();

            foreach (Assembly asm in allAsm)
            {
                GetDerivedTypes(derivedList, asm, baseType);
            }

            return derivedList;
        }

        /// <summary>
        /// Finds all types derived from baseType and adds them to the specified List.
        /// </summary>
        /// <param name="list">The list to add the found types to.</param>
        /// <param name="baseType">The base type you want derived types for.</param>
        public static void GetDerivedTypes ( List<Type> list, Type baseType )
        {
            Assembly[] allAsm = AppDomain.CurrentDomain.GetAssemblies();

            foreach (Assembly asm in allAsm)
            {
                GetDerivedTypes(list, asm, baseType);
            }
        }

        /// <summary> This calls System.Type.GetNestedTypes() on the origType and all base classes and returns the combined result. </summary>
        public static Type[] GetNestedTypesInInheritanceTree(Type origType, BindingFlags flags)
        {
            List<Type> combinedTypes=new List<Type>();

            Type curType=origType;
            while (curType!=null)
            {
                foreach (Type nestedType in curType.GetNestedTypes(flags))
                {
                    bool exists=false;
                    foreach (Type existingType in combinedTypes)
                    {
                        if (nestedType.Name==existingType.Name)
                        {
                            exists=true;
                            break;
                        }
                    }

                    if (!exists)
                    {
                        combinedTypes.Add(nestedType);
                    }
                }
                curType=curType.BaseType;
            }

            return combinedTypes.ToArray();
        }
    }
}
