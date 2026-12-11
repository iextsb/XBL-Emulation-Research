using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Security.Permissions;
using System.Text;

namespace STF.common.config
{
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
    public sealed class ConfigAttribute : Attribute
    {
        private readonly string _component;

        public ConfigAttribute(string component)
        {
            _component = component;
        }


        public string Component
        {
            get
            {
                return _component;
            }
        }

        [PermissionSet(SecurityAction.LinkDemand, Name = "FullTrust")]
        public static string GetComponent()
        {
            if (_CachedComponent != null)
            {
                return _CachedComponent;
            }

            // We can't user the assembly-qualified or this will fail test code, such as StfLive 
            string typeName = typeof(ConfigAttribute).FullName;
            string component = null;

            List<Assembly> assemblyList = new List<Assembly>();

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    object[] attributes = assembly.GetCustomAttributes(false);

                    foreach (object attribute in attributes)
                    {
                        Type attributeType = ((Attribute)attribute).GetType();
                        if (attributeType.FullName != typeName) continue;
                        MemberInfo[] nameMemberList = attributeType.GetMember("Component");

                        if (nameMemberList == null || nameMemberList.Length == 0)
                        {
                            throw new InvalidOperationException(
                                "ConfigAttribute must have a readable string property named 'Component'." +
                                "The property cannot be found on '" + attributeType.AssemblyQualifiedName + "'"
                            );
                        }

                        PropertyInfo configNameProperty = nameMemberList[0] as PropertyInfo;

                        if (configNameProperty == null)
                        {
                            throw new InvalidOperationException(
                                "ConfigAttribute must have a read-only string property named 'Component'." +
                                "A member by that name was found on '" + attributeType.AssemblyQualifiedName + "', but it is not a property."
                            );
                        }

                        if (!configNameProperty.CanRead)
                        {
                            throw new InvalidOperationException(
                                "ConfigAttribute must have a readable string property named 'Component'." +
                                "A property by that name was found on '" + attributeType.AssemblyQualifiedName + "', but it is not readable."
                            );
                        }

                        if (configNameProperty.PropertyType != typeof(string))
                        {
                            throw new InvalidOperationException(
                                "ConfigAttribute must have a readable string property named 'Component'." +
                                "A readable property by that name was found on '" + attributeType.AssemblyQualifiedName + "', but it is not a string"
                            );
                        }

                        // record the name. we keep going looking for more, and 
                        // will overwrite this if we find  others.  it is  okay
                        // though because we throw later if  we  find  mulitple

                        assemblyList.Add(assembly);
                        component = (string)configNameProperty.GetValue(attribute, null);
                    }
                }

                catch (FileNotFoundException)
                {
                    // if we can't load one of the files in the manifest,  then
                    // that is okay.  we just won't get any attributes from  it
                }
            }

            // We expect exactly one assembly.  Anything more is ambiguous
            // and we throw with enough info to track it down and  resolve

            if (assemblyList.Count > 1)
            {
                StringBuilder stringBuilder = new StringBuilder();
                stringBuilder.AppendLine("Multiple assemblies in the same process are attributed with the ConfigAttribute.  Instances were found in:\r\n");

                foreach (Assembly assembly in assemblyList)
                {
                    stringBuilder.AppendFormat("    {0} ({1})\r\n", assembly.FullName, assembly.GlobalAssemblyCache ? "Loaded from GAC" : assembly.Location);
                }

                throw new InvalidOperationException(stringBuilder.ToString());
            }

            if (component != null)
                _CachedComponent = component;
            else
            {
                // No assemblies were marked with ComponentNameAttribute - lets return the process name
                _CachedComponent = Process.GetCurrentProcess().ProcessName;
            }

            return _CachedComponent;
        }

        [PermissionSet(SecurityAction.LinkDemand, Name = "FullTrust")]
        public static string GetFriendlyComponent()
        {
            return FriendlyComponent.Get(GetComponent());
        }
        
        private static string _CachedComponent = null;

    }
}
