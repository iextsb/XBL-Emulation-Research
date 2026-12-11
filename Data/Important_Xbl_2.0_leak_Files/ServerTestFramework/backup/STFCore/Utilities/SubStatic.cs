using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Used to make class variables class-static, as in each inherited subclass has it's own static instance of the class 
    /// variable.  Normally, when a field is static in a base class, all subclasses share one instance of this field.  
    /// Sometimes it is important that each subclass of a particular base class each have its own instance.
    /// 
    /// To use:
    ///    - Pick a field in a base class for which you want a static instance per sub class.
    ///    - Add a [SubStatic] attribute to that field.
    ///    - Call SubStatics.Initialize(this) in the constructor for the base class.
    ///    
    ///    If the constructor for this field type requires parameters, adjust them on the SubStaticAttribute.
    ///    Example:
    ///      [SubStatic(ParameterTypes=new Type[] {typeof(int)}, Parameters=new object[] {2})]
    /// </summary>
    public class SubStatics
    {
        private static Hashtable ht = new Hashtable();

        /// <summary>
        /// Initialize should be called in the constructor of any class that has SubStaticAttributes so that they are 
        /// actually initialized or set into the appropriate fields.
        /// </summary>
        /// <param name="target">A reference to the class containing fields with SubStaticAttributes.  Usually the "this" 
        /// keyword.</param>
        static public void Initialize(object target)
        {
            Type targetType = target.GetType();
            FieldInfo[] fields = target.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                Attribute attr = Attribute.GetCustomAttribute(field, typeof(SubStaticAttribute), true);
                if (attr != null)
                {
                    object item = GetStatic(target.GetType(), field, (SubStaticAttribute)attr);

                    field.SetValue(target, item);
                }
            }
        }

        /// <summary>
        /// Use this function to get a SubStatic from a class without having to create an instance of the class.
        /// </summary>
        /// <param name="owner">The type of the class that contains the SubStatic.</param>
        /// <param name="fieldName">The field name of the SubStatic item you are interested in.</param>
        /// <returns>The SubStatic instance for the supplied field</returns>
        public static object GetStatic(Type owner, string fieldName)
        {
            return GetStatic(owner, (FieldInfo)owner.GetMember(fieldName)[0], null);
        }

        private static object GetStatic(Type owner, FieldInfo field, SubStaticAttribute attr)
        {
            // Check to see if this SubStatic has already been created.

            lock (ht)
            {
                object item = ht[GetFieldHash(owner, field)];
                if (item != null)
                    return item;

                // Query construction info from the field
                if (attr == null)
                {
                    attr = (SubStaticAttribute)Attribute.GetCustomAttribute(field, typeof(SubStaticAttribute), true);
                    if (attr == null)
                        throw new Exception("Field does not have a SubStaticAttribute.");
                }

                // Create the object of type "type"
                ConstructorInfo ci = field.FieldType.GetConstructor(attr.ParameterTypes);
                if (ci == null)
                    throw new Exception("Constructor with given types not found.");

                item = ci.Invoke(attr.Parameters);
                ht[GetFieldHash(owner, field)] = item;

                return item;
            }
        }

        public static void SetStatic(Type owner, string fieldName, object item)
        {
            SetStatic(owner, (FieldInfo)owner.GetMember(fieldName)[0], item);
        }

        private static void SetStatic(Type owner, FieldInfo field, object item)
        {
            lock (ht)
            {
                Debug.Assert(Attribute.GetCustomAttribute(field, typeof(SubStaticAttribute), true) as SubStaticAttribute != null);
                Debug.Assert(field.FieldType == item.GetType());

                ht[GetFieldHash(owner, field)] = item;
                field.SetValue(owner, item);
            }
        }

        static private string GetFieldHash(Type owner, FieldInfo field)
        {
            return owner.FullName + "." + field.Name;
        }
    }

    /// <summary>
    /// Add this attribute to a field to make it SubStatic.
    /// ParameterTypes and Parameters are nescessary to use when constructor for the SubStatic field has parameters
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple=false, Inherited=true)]
    public class SubStaticAttribute : Attribute
    {
        /// <summary>
        /// Array of the parameter types for the constructor of the SubStatic type.
        /// </summary>
        public Type[] ParameterTypes = Type.EmptyTypes;

        /// <summary>
        /// Array of the parameters for the constructor of the SubStatic type.
        /// </summary>
        public object[] Parameters = null;
    }
}
