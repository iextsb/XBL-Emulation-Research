using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Reflection;
using System.Reflection.Emit;

using xonline.core.wiredata;
using xonline.common.exceptions;

namespace xonline.common.service
{
    using TypeSerializers = Dictionary<Type, Delegate>;

    // Thrown during WireDatainitialization for bad field types, bad attributes, etc.
    public sealed class WireInfoInitException : Exception
    {
        public WireInfoInitException(Type type, FieldInfo field, string message)
            :
            base(string.Format(
                    "Failed to initialize WireData serializer.\nClass: {0}\nField: {1}\nMessage: '{2}'",
                    type != null ? type.Name : "(n/a)",
                    field != null ? field.Name : "(n/a)",
                    message)) { }
    }

    internal sealed class RetvalBinder : Binder
    {
        Type _type;
        internal RetvalBinder(Type t)
        {
            _type = t;
        }

        public override FieldInfo BindToField(BindingFlags bindingAttr, FieldInfo[] match, object value, System.Globalization.CultureInfo culture)
        {
            throw new Exception("The method or operation is not implemented.");
        }

        public override MethodBase BindToMethod(BindingFlags bindingAttr, MethodBase[] match, ref object[] args, ParameterModifier[] modifiers, System.Globalization.CultureInfo culture, string[] names, out object state)
        {
            throw new Exception("The method or operation is not implemented.");
        }

        public override object ChangeType(object value, Type type, System.Globalization.CultureInfo culture)
        {
            throw new Exception("The method or operation is not implemented.");
        }

        public override void ReorderArgumentArray(ref object[] args, object state)
        {
            throw new Exception("The method or operation is not implemented.");
        }

        public override MethodBase SelectMethod(
                                        BindingFlags bindingAttr,
                                        MethodBase[] match,
                                        Type[] types,
                                        ParameterModifier[] modifiers)
        {
            foreach (MethodBase m in match)
            {
                MethodInfo method = (MethodInfo)m;
                if (method.ReturnType == _type)
                    return m;
            }

            return null;
        }

        public override PropertyInfo SelectProperty(BindingFlags bindingAttr, PropertyInfo[] match, Type returnType, Type[] indexes, ParameterModifier[] modifiers)
        {
            throw new Exception("The method or operation is not implemented.");
        }
    }


    // The dynamic methods will have this signature.  We  will
    // use the following delegates to invoke and refer to them.

    public delegate void WireDataReadDelegate(WireData o, BinaryReader br);
    public delegate void WireDataWriteDelegate(WireData o, BinaryWriter bw);
    public delegate int WireDataSizeofDelegate(WireData o);
    public delegate void WireDataToStringDelegate(WireData o, StringBuilder sb, int indent);
    public delegate void WireDataValidateDelegate(WireData o);
    public delegate bool WireDataEncryptionRequiredDelegate(WireData o);

    // Generates, stores and provides access to the dynamic serialization methods 
    // generated for each WireDatatype
    public static class WireDataSerializerCache
    {
        // Dictionary of Serializers per WireDatatype
        static volatile Dictionary<Type, TypeSerializers> _typeSerializers = new Dictionary<Type, TypeSerializers>();
        static AssemblyBuilder _asmBdr;
        static ModuleBuilder _modBdr;

        static object _syncRoot = new object();

        sealed class WireDataTypeInfo
        {
            public Type type;
            public Dictionary<string, MethodBuilder> methodBuilders;
        }

        public static void GenerateSerializers(string assemblyName)
        {
            GenerateSerializers(assemblyName, Assembly.GetExecutingAssembly());
        }

        // Generate dynamic serializer methods for WireDatatypes.
        public static void GenerateSerializers(string assemblyName, params Assembly[] assemblies)
        {
            Version ver = typeof(WireDataSerializerCache).Assembly.GetName().Version;
            // Create a new dynamic assembly, a new dynamic module and a new dynamic type 
            // on the current AppDomain. Only one type will be used to hold all the 
            // dynaminc methods.
            string assemblyFileName = assemblyName + ".dll";
            AssemblyBuilder asmBdr = AppDomain.CurrentDomain.DefineDynamicAssembly(
                new AssemblyName(assemblyName) { Version = ver },
                AssemblyBuilderAccess.Save);

            ModuleBuilder modBdr = asmBdr.DefineDynamicModule(assemblyFileName, assemblyFileName);

            // Generate context objects for each WireDatatype in specified assembly. At the 
            // same time generate all method builders for each type. These can 
            // be used to generate calls to these methods before they are finished.
            foreach (Assembly assembly in assemblies)
            {
                foreach (Type type in assembly.GetTypes())
                {
                    if (type.IsSubclassOf(typeof(WireData)))
                    {
                        EmitMethodsForType(modBdr, type, null);
                    }
                }
            }

            asmBdr.Save(assemblyFileName);
        }
        class SerializerMethodOptions
        {
            public string Name;
            public BindingFlags GetMethodFlags = BindingFlags.Default;
            public Action<MethodBuilder, Type, FieldContext[]> EmitMethod;

            public Type DelegateType
            {
                get
                {
                    return _delegate;
                }
                set
                {
                    if (value != null && !value.IsSubclassOf(typeof(Delegate)))
                    {
                        throw new Exception("Type specified must be a delegate type");
                    }
                    _delegate = value;
                    if (_delegate != null)
                    {
                        GenerateTypes();
                    }
                }
            }

            public Type ReturnType
            {
                get; private set;
            }

            public Type[] ParamTypes
            {
                get; private set;
            }

            Type _delegate;

            void GenerateTypes()
            {
                var m = _delegate.GetMethod("Invoke");
                ReturnType = m.ReturnType;
                ParamTypes = m.GetParameters().Select(p => p.ParameterType).ToArray();
            }
        };

        static List<SerializerMethodOptions> _methodsList = new List<SerializerMethodOptions>
        {
            new SerializerMethodOptions
            {
                Name = "Read",
                DelegateType = typeof(WireDataReadDelegate),
                EmitMethod = ReadSerializer.EmitMethod,
            },
            new SerializerMethodOptions
            {
                Name = "Write",
                DelegateType = typeof(WireDataWriteDelegate),
                EmitMethod = WriteSerializer.EmitMethod,
            },
            new SerializerMethodOptions
            {
                Name = "SizeOf",
                DelegateType = typeof(WireDataSizeofDelegate),
                EmitMethod = SizeofSerializer.EmitMethod,
            },
            new SerializerMethodOptions
            {
                Name = "ToString",
                GetMethodFlags = BindingFlags.Public | BindingFlags.Static,
                DelegateType = typeof(WireDataToStringDelegate),
                EmitMethod = ToStringSerializer.EmitMethod,
            },
            new SerializerMethodOptions
            {
                Name = "Validate",
                DelegateType = typeof(WireDataValidateDelegate),
                EmitMethod = EmitMethodValidate,
            },
            new SerializerMethodOptions
            {
                Name = "IsEncryptionRequired",
                DelegateType = typeof(WireDataEncryptionRequiredDelegate),
                EmitMethod = EncryptionRequiredSerializer.EmitMethod,
            },
        };

        static void EmitMethodsForType(ModuleBuilder modBdr, Type type, Dictionary<Type, TypeSerializers> dict)
        {
            TypeBuilder typeBdr = modBdr.DefineType(
                type.FullName + "Serializer",
                TypeAttributes.AutoClass | TypeAttributes.Class | TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit);

            WireDataTypeInfo wdtype = new WireDataTypeInfo();
            wdtype.type = type;

            wdtype.methodBuilders = _methodsList
                            .Select(m => typeBdr.DefineMethod(m.Name, MethodAttributes.Public | MethodAttributes.Static, m.ReturnType, m.ParamTypes))
                            .ToDictionary(m => m.Name);

            // This is where most of the magic happens. Emit the IL for Read, Write and 
            // ToString methods.
            EmitMethods(wdtype);

            // All methods are done. Call CreateType() to finish generating the type.  
            // After this the methods are ready to be used.
            Type dynamicType = typeBdr.CreateType();

            if (dict != null)
            {
                // Store method delegates in order to be retrieved for later use.
                TypeSerializers serializers = (from m in _methodsList
                               let minfo = m.GetMethodFlags == BindingFlags.Default ? dynamicType.GetMethod(m.Name) : dynamicType.GetMethod(m.Name, m.GetMethodFlags)
                               select Delegate.CreateDelegate(m.DelegateType, minfo))
                              .ToDictionary(d => d.GetType());

                dict.Add(type, serializers);
            }
        }

        static void EnsureSerializersFor(Type t)
        {
            if (!_typeSerializers.ContainsKey(t))
            {
                lock (_syncRoot)
                {
                    if (!_typeSerializers.ContainsKey(t))
                    {
                        if (_asmBdr == null)
                        {
                            Version ver = typeof(WireDataSerializerCache).Assembly.GetName().Version;

                            _asmBdr = AppDomain.CurrentDomain.DefineDynamicAssembly(
                                new AssemblyName("WireDataSerializerAssembly") { Version = ver },
                                AssemblyBuilderAccess.Run);
                        }

                        if (_modBdr == null)
                        {
                            _modBdr = _asmBdr.DefineDynamicModule("WireDataSerializerModule");
                        }

                        Dictionary<Type, TypeSerializers> newSerializers = new Dictionary<Type, TypeSerializers>(_typeSerializers);
                        EmitMethodsForType(_modBdr, t, newSerializers);

                        // Since there is no single-writer semantic guaranteed by the dictionary, replacing the whole dictionary
                        // in one swoop.  volatile _typeSerializers guarantees that assignment is after object is complete.
                        _typeSerializers = newSerializers;
                    }
                }
            }
        }

        // Retrieve the serializer given the delegate type
        static internal T GetSerializerFor<T>(Type t)
            where T : class
        {
            EnsureSerializersFor(t);
            return (T)(object)_typeSerializers[t][typeof(T)];
        }

        // Store context about a field while a field is being processed.
        class FieldContext
        {
            public WireInfoAttribute wdattr = null;
            public FieldInfo field = null;
            public FieldContext sizeParam = null;
            public FieldContext sizeOf = null;
            public LocalBuilder encodedBlob = null;
        }

        private static void ListFieldsInSubclasses(Type type, List<FieldInfo> outlist)
        {
            if (type == typeof(WireData))
            {
                return;
            }

            ListFieldsInSubclasses(type.BaseType, outlist);

            FieldInfo[] fieldsRaw = type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            for (int i = 0; i < fieldsRaw.Length; i++)
            {
                outlist.Add(fieldsRaw[i]);
            }
        }

        static MethodInfo GetConversionMethod(Type fromType, Type toType)
        {
            // Allow for conversion to exist on either class, source or destination.
            // Prefer explicit conversion to implicit conversion.
            return
                // class fromType { public static operator explicit toType(fromType); }
                fromType.GetMethod("op_Explicit", BindingFlags.Static | BindingFlags.Public,
                             new RetvalBinder(toType), new Type[] { fromType }, null) ??
                // class toType { public static operator explicit toType(fromType); }
                toType.GetMethod("op_Explicit", new Type[] { fromType }) ??
                // class fromType { public static operator implicit toType(fromType); }
                fromType.GetMethod("op_Implicit", BindingFlags.Static | BindingFlags.Public,
                             new RetvalBinder(toType), new Type[] { fromType }, null) ??
                // class toType { public static operator implicit toType(fromType); }
                toType.GetMethod("op_Implicit", new Type[] { fromType });
        }

        // Emit IL for the Reader and Writer method for a WireDatatype.
        static void EmitMethods(
            WireDataTypeInfo wdtype)
        {
            try
            {
                //
                //if (wdtype.type.IsAbstract)
                //{
                //    throw new WireInfoInitException(wdtype.type, null, "Cannot directly serialize an abstract class");
                //}

                // Make a list of fields and do some preliminary checking.
                List<FieldContext> fields = new List<FieldContext>();
                List<FieldInfo> fieldsList = new List<FieldInfo>();
                ListFieldsInSubclasses(wdtype.type, fieldsList);
                foreach (FieldInfo fieldInfo in fieldsList)
                {
                    object[] customAttrs = fieldInfo.GetCustomAttributes(
                        typeof(WireInfoAttribute),
                        false);

                    WireInfoAttribute wdattr = customAttrs.Length == 1 ?
                        (WireInfoAttribute)customAttrs[0] :
                        WireInfoAttribute.None;

                    if (wdattr.Serialize)
                    {
                        bool supportedType =
                            (!fieldInfo.FieldType.IsArray && WireDataGenerator.IsSupportedFieldType(fieldInfo.FieldType)) ||
                            (fieldInfo.FieldType.IsArray && WireDataGenerator.IsSupportedFieldType(fieldInfo.FieldType.GetElementType()) && fieldInfo.FieldType != typeof(string[]));

                        // Determine if the field has a SerializeAs parameter that can be used to convert the datatype
                        Type fieldType = fieldInfo.FieldType.IsArray ? fieldInfo.FieldType.GetElementType() : fieldInfo.FieldType;
                        customAttrs = fieldType.GetCustomAttributes(typeof(WireInfoAttribute), false);
                        WireInfoAttribute fieldAttr = customAttrs.Length == 1 ? (WireInfoAttribute)customAttrs[0] : WireInfoAttribute.None;

                        if (!supportedType)
                        {
                            // If there is another type used for serialization, use that.
                            if (wdattr.SerializeAs == null && fieldAttr.SerializeAs == null)
                            {
                                throw new WireInfoInitException(wdtype.type,
                                    fieldInfo,
                                    "Type '" + fieldInfo.FieldType.FullName + "' not supported.");
                            }
                            else
                            {
                                // Going to stomp over the default, so allocate a new object.
                                if (wdattr == WireInfoAttribute.None && fieldAttr.SerializeAs != null)
                                {
                                    wdattr = new WireInfoAttribute();
                                }
                                wdattr.SerializeAs = wdattr.SerializeAs ?? fieldAttr.SerializeAs;

                                // Now that we know the type has a serializer, confirm that there are implicit conversion operators to the desired type.
                                if (!WireDataGenerator.IsSupportedFieldType(wdattr.SerializeAs) ||
                                    (WireDataGenerator.IsSupportedFieldType(wdattr.SerializeAs) && wdattr.SerializeAs == typeof(string)))
                                {
                                    throw new WireInfoInitException(wdtype.type,
                                        fieldInfo,
                                        "Type '" + fieldInfo.FieldType.FullName + "' which has SerializeAs type '" + wdattr.SerializeAs.FullName + "' which is not supported.");
                                }

                                if ( GetConversionMethod(fieldType, wdattr.SerializeAs) == null || GetConversionMethod(wdattr.SerializeAs, fieldType) == null )
                                {
                                    throw new WireInfoInitException(wdtype.type,
                                        fieldInfo,
                                        "Type '" + fieldInfo.FieldType.FullName + "' does not have conversion operators to and from SerializeAs type '" + wdattr.SerializeAs.FullName + "'.");
                                }
                            }
                        }
                        else if (wdattr.SerializeAs != null || fieldAttr.SerializeAs != null)
                        {
                            throw new WireInfoInitException(wdtype.type,
                                fieldInfo,
                                "Native Wiredata type " + fieldInfo.FieldType.FullName + " does not support SerializeAs");
                        }
                        else if (wdattr.NullTerminate && fieldInfo.FieldType != typeof(string))
                        {
                            throw new WireInfoInitException(wdtype.type,
                                fieldInfo,
                                "NullTerminate is only supported for string field types");
                        }
                    }

                    FieldContext fieldContext = new FieldContext();
                    fieldContext.wdattr = wdattr;
                    fieldContext.field = fieldInfo;
                    fields.Add(fieldContext);
                }

                // XB360CS 27492: TODO Still think this is not right, but can't change entire tree yet.  Code will do correct thing
                //if (fields.Count == 0)
                //{
                //    throw new WireInfoInitException(wdtype.type, null, "There are no fields to serialize");
                //}

                // Fill out dependencies. Fields with the SizeParam attribute are dependent on the 
                // field with that name. Fields in the SizeParam attribute must be defined before 
                // their dependents.
                for (int i = 0; i < fields.Count; i++)
                {
                    FieldContext fieldContext = fields[i];

                    if (!fieldContext.wdattr.Serialize)
                    {
                        continue;
                    }

                    if (fieldContext.wdattr.BigEndian)
                    {
                        Type typeParam = fieldContext.field.FieldType;
                        if (
                            !(
                              WireDataGenerator.IsSupportedBigEndianType(typeParam) ||
                              (typeParam.IsArray && WireDataGenerator.IsSupportedBigEndianType(typeParam.GetElementType())) ||
                              (typeParam.IsEnum && WireDataGenerator.IsSupportedBigEndianType(Enum.GetUnderlyingType(typeParam))) ||
                              (fieldContext.wdattr.SerializeAs != null && WireDataGenerator.IsSupportedBigEndianType(fieldContext.wdattr.SerializeAs)) 
                             )
                           )
                        {
                            throw new WireInfoInitException(
                                wdtype.type, fieldContext.field,
                                "Field specifies a 'BigEndian' attribute has an unsupported " +
                                    "type. Valid types are: {short, ushort, int, uint, long, ulong (and enums based on those types), float, double, DateTime, or Guid, and arrays of the referenced types}."
                                   );
                        }
                    }

                    if (fieldContext.wdattr.SizeParam != null)
                    {
                        if (fieldContext.wdattr.ArraySize != -1)
                        {
                            throw new WireInfoInitException(
                                wdtype.type, fieldContext.field,
                                String.Format("Field '{0}' can not have both a SizeParam and an ArraySize", fieldContext.field.Name));
                        }

                        for (int j = i - 1; j >= 0; j--)
                        {
                            if (fields[j].field.Name == fieldContext.wdattr.SizeParam)
                            {
                                Type typeSizeParam = fields[j].field.FieldType;
                                if (typeSizeParam != typeof(Byte) &&
                                   // typeSizeParam != typeof(SByte) &&
                                   typeSizeParam != typeof(Int16) &&
                                   typeSizeParam != typeof(UInt16) &&
                                   typeSizeParam != typeof(Int32) &&
                                   typeSizeParam != typeof(UInt32) &&
                                   typeSizeParam != typeof(Int64) &&
                                   typeSizeParam != typeof(UInt64))
                                {
                                    throw new WireInfoInitException(
                                        wdtype.type, fieldContext.field,
                                        string.Format(
                                            "Field '{0}' specified in 'SizeParam' attribute has an unsupported " +
                                            "type. Valid types are: {byte, short, ushort, int, uint, long, ulong}.",
                                            fieldContext.wdattr.SizeParam));
                                }

                                fieldContext.sizeParam = fields[j];
                                fields[j].sizeOf = fieldContext;
                                break;
                            }
                        }

                        if (fieldContext.sizeParam == null)
                        {
                            throw new WireInfoInitException(
                                wdtype.type, fieldContext.field,
                                string.Format("Field '{0}' specified in 'SizeParam' attribute does not exist",
                                              fieldContext.wdattr.SizeParam));
                        }
                    }

                    if (fieldContext.wdattr.SizeParam == null && fieldContext.wdattr.ArraySize == -1
                        && (fieldContext.field.FieldType == typeof(string) || fieldContext.field.FieldType.IsArray))
                    {
                        for (int j = i - 1; j >= 0; j--)
                        {
                            if (fields[j].field.Name == fieldContext.field.Name + "Len")
                            {
                                Type typeSizeParam = fields[j].field.FieldType;
                                if (typeSizeParam != typeof(Byte) &&
                                   // typeSizeParam != typeof(SByte) &&
                                   typeSizeParam != typeof(Int16) &&
                                   typeSizeParam != typeof(UInt16) &&
                                   typeSizeParam != typeof(Int32) &&
                                   typeSizeParam != typeof(UInt32) &&
                                   typeSizeParam != typeof(Int64) &&
                                   typeSizeParam != typeof(UInt64))
                                {
                                    throw new WireInfoInitException(
                                        wdtype.type, fieldContext.field,
                                        string.Format(
                                            "Field '{0}' as length for field '{1}' has an unsupported " +
                                            "type. Valid types are: {byte, short, ushort, int, uint, long, ulong}.",
                                            fields[j].field.Name, fields[i].field.Name));
                                }

                                fieldContext.sizeParam = fields[j];
                                fields[j].sizeOf = fieldContext;
                                break;
                            }
                        }
                    }

                    if ((fieldContext.field.FieldType.IsArray || fieldContext.field.FieldType == typeof(string)) &&
                            fieldContext.sizeParam == null && fieldContext.wdattr.ArraySize == -1)
                    {
                        throw new WireInfoInitException(
                            wdtype.type, fieldContext.field,
                            String.Format("Field '{0}' must have either an ArraySize, a SizeParam or there must be a field named '{0}Len'.",
                                            fieldContext.field.Name));
                    }
                }

                // Emit the Reader and Writer methods
                FieldContext[] fieldsArray = fields.ToArray();

                foreach (var m in _methodsList)
                {
                    m.EmitMethod(wdtype.methodBuilders[m.Name], wdtype.type, fieldsArray);
                }
            }
            catch (WireInfoInitException e)
            {
                // An exception had occurred during initialization, but we can't report it now.  There is a possiblity that the method
                // will never be called, so there is no reason to throw the exception early.  Instead, emit throwing the exception in the
                // methods.

                foreach (var bdr in wdtype.methodBuilders.Values)
                {
                    new WireDataGenerator(bdr).EmitThrowException(e.Message);
                }
            }
            catch (Exception e)
            {
                throw new Exception("Unable to generate serializers for type '" + wdtype.type.Name + "'", e);
            }
        }

        class SerializerBase : WireDataGenerator
        {
            protected Type rootType { get; private set; }

            public SerializerBase(MethodBuilder builder, Type type) : base(builder)
            {
                rootType = type;
            }


            public void EmitSchemaVersionCheck(
                WireInfoAttribute wdattr,
                Action emitTask
            )
            {
                EmitMinMaxCheck(
                    wdattr.MinSchemaVersionVal, wdattr.MaxSchemaVersionVal,
                    delegate { Emit(OpCodes.Ldfld, typeof(WireData).GetField("SchemaVersion")); },
                    emitTask
                );
            }

            public void EmitArrayLength(
                FieldContext field
            )
            {
                EmitArrayLength(
                    LoadDelegate(field.field),
                    false
                );
            }
        }

        class EncryptionRequiredSerializer : SerializerBase
        {
            private EncryptionRequiredSerializer(MethodBuilder builder, Type type)
            : base (builder, type)
            {}

            private void Emit()
            {
                object[] attributes = rootType.GetCustomAttributes(typeof(WireDataEncryptionAttribute), true);
                if ((attributes == null) || (attributes.Length == 0))
                {
                    EmitZero();
                    Emit(OpCodes.Ret);
                    return;
                }

                EmitMethodHeader(rootType);

                // WireDataEncryptionAttribute.StringToVersion(attribute.AsOfSchemaVersion)
                WireDataEncryptionAttribute attribute = (WireDataEncryptionAttribute)attributes[0];
                uint version = WireDataEncryptionAttribute.StringToVersion(attribute.AsOfSchemaVersion).GetValueOrDefault();
                EmitConst((int)version);

                // this.SchemaVersion
                EmitLoad(typeof(WireData).GetField("SchemaVersion"));

                // WireDataEncryptionAttribute.StringToVersion(attribute.AsOfSchemaVersion) <= this.SchemaVersion
                //   There is no "less than or equals opcode, so doing instead:
                //   (WireDataEncryptionAttribute.StringToVersion(attribute.AsOfSchemaVersion) > this.SchemaVersion) == false
                Emit(OpCodes.Cgt_Un);
                EmitZero();
                Emit(OpCodes.Ceq);
                Emit(OpCodes.Ret);
            }

            internal static void EmitMethod(MethodBuilder builder, Type type, FieldContext[] ignored)
            {
                (new EncryptionRequiredSerializer(builder, type)).Emit();
            }

        }

        class SizeofSerializer : SerializerBase
        {
            bool hdrCreated;
            int constLength;

            private SizeofSerializer(MethodBuilder builder, Type type)
            : base (builder, type)
            {}

            void EnsureHeaderCreated()
            {
                if (hdrCreated)
                    return;

                EmitMethodHeader(rootType);

                DeclareLocal(typeof(int));
                EmitZero();
                Emit(OpCodes.Stloc_1);

                DeclareLocal(typeof(UTF8Encoding));
                Emit(OpCodes.Ldnull);
                Emit(OpCodes.Stloc_2);

                hdrCreated = true;
            }

            static Dictionary<Type, int> serializeLens = new Dictionary<Type, int>
            {
                { typeof(bool), sizeof(bool) },
                { typeof(sbyte), sizeof(sbyte) },
                { typeof(byte), sizeof(byte) },
                { typeof(short), sizeof(short) },
                { typeof(ushort), sizeof(ushort) },
                { typeof(int), sizeof(int) },
                { typeof(uint), sizeof(uint) },
                { typeof(long), sizeof(long) },
                { typeof(ulong), sizeof(ulong) },
                { typeof(float), sizeof(float) },
                { typeof(double), sizeof(double) },
                { typeof(DateTime), sizeof(long) },
                { typeof(Guid), 16 },
                { typeof(decimal), 16 },            
            };

            static bool TryGetConstLengthFromType(
                Type type,
                out int len)
            {
                len = 0;

                if (type.IsEnum)
                {
                    type = Enum.GetUnderlyingType(type);
                }

                return serializeLens.TryGetValue(type, out len);
            }

            void EmitAddToLocalSize(Action loadAddend)
            {
                Emit(OpCodes.Ldloc_1);
                loadAddend();
                Emit(OpCodes.Add);
                Emit(OpCodes.Stloc_1);
            }

            void EmitIfSchemaVersionSensitive(FieldContext field, int len)
            {
                if (IsSchemaVersionSensitive(field))
                {
                    EnsureHeaderCreated();

                    EmitSchemaVersionCheck(
                        field.wdattr,
                        delegate()
                        {
                            EmitAddToLocalSize(
                                delegate()
                                {
                                    EmitConst(len);
                                });
                        });
                }
                else
                {
                    constLength += len;
                }
            }

            Action PrepareFieldForEmit(FieldContext field, out int sizeToAdd)
            {
                Type fieldType = field.field.FieldType;

                if (!fieldType.IsArray && field.wdattr.SerializeAs != null)
                {
                    fieldType = field.wdattr.SerializeAs;
                }

                sizeToAdd = 0;

                if (TryGetConstLengthFromType(fieldType, out sizeToAdd))
                {
                    return null;
                }
                else if (fieldType == typeof(char))
                {
                    return delegate()
                    {
                        EmitAddToLocalSize(
                            delegate()
                            {
                                EmitCall(OpCodes.Call, typeof(Encoding).GetProperty("UTF8").GetGetMethod(), null);
                                Emit(OpCodes.Ldloc_0);
                                if (field.wdattr.SerializeAs != null)
                                {
                                    Emit(OpCodes.Ldfld, field.field);
                                    EmitCall(
                                        OpCodes.Call,
                                        GetConversionMethod(field.field.FieldType, field.wdattr.SerializeAs),
                                        null);
                                    LocalBuilder l = DeclareLocal(field.wdattr.SerializeAs);
                                    Emit(OpCodes.Stloc, l);
                                    Emit(OpCodes.Ldloca, l);
                                }
                                else
                                {
                                    Emit(OpCodes.Ldflda, field.field);
                                }
                                EmitConst(1);
                                EmitCall(
                                    OpCodes.Callvirt,
                                    typeof(Encoding).GetMethod("GetByteCount", new Type[] { typeof(char*), typeof(int) }),
                                    null);
                            });
                    };
                }
                else if (fieldType == typeof(string))
                {
                    if (field.wdattr.ArraySize != -1)
                    {
                        sizeToAdd = field.wdattr.ArraySize;

                        if (field.wdattr.NullTerminate)
                        {
                            sizeToAdd++;
                        }

                        return null;
                    }
                    else
                    {
                        return delegate()
                        {
                            // Emit estimation of string size
                            EmitNullCheck(
                                    LoadDelegate(field.field),
                                    delegate() 
                                    {
                                        EmitAddToLocalSize(
                                        delegate()
                                        {
                                            EmitCall(OpCodes.Call, typeof(Encoding).GetProperty("UTF8").GetGetMethod(), null);
                                            EmitLoad(field.field);
                                            EmitCall(
                                                OpCodes.Callvirt,
                                                typeof(Encoding).GetMethod("GetByteCount", new Type[] { typeof(string) }),
                                                null);
                                            if (field.wdattr.NullTerminate)
                                            {
                                                EmitConst(1);
                                                Emit(OpCodes.Add);
                                            }
                                        });
                                });
                        };
                    }
                }
                else if (fieldType.IsSubclassOf(typeof(WireData)))
                {
                    return delegate()
                    {
                        EmitNullCheck(
                            LoadDelegate(field.field),

                            delegate()
                            {
                                EmitAddToLocalSize(
                                    delegate()
                                    {
                                        EmitLoad(field.field);
                                        if (field.wdattr.SerializeAs != null)
                                        {
                                            EmitCall(OpCodes.Call, GetConversionMethod(field.field.FieldType, field.wdattr.SerializeAs), null);
                                        }
                                        EmitCall(OpCodes.Callvirt, fieldType.GetProperty("SerializedSize").GetGetMethod(), null);
                                    });
                            });
                    };
                }
                else if (fieldType.IsArray)
                {
                    Type elemType = field.wdattr.SerializeAs ?? fieldType.GetElementType();

                    int outLen;
                    if (TryGetConstLengthFromType(elemType, out outLen))
                    {
                        // If there is a static arraysize parameter, then compute total length
                        if (field.wdattr.ArraySize != -1)
                        {
                            sizeToAdd = outLen * field.wdattr.ArraySize;
                            return null;
                        }
                        else
                        {
                            return delegate()
                            {
                                EmitNullCheck(
                                    LoadDelegate(field.field),
                                    delegate()
                                    {
                                        EmitAddToLocalSize(
                                            delegate()
                                            {
                                                EmitArrayLength(field);
                                                if (outLen != 1)
                                                {
                                                    EmitConst(outLen);
                                                    Emit(OpCodes.Mul);
                                                }
                                            });
                                    });
                            };
                        }
                    }
                    else
                    {
                        return delegate()
                        {
                            EmitNullCheck(
                                LoadDelegate(field.field),
                                delegate()
                                {
                                    // Iterate through fields to calculate size
                                    EmitIncrementalLoop(
                                        delegate(LocalBuilder l)
                                        {
                                            if (elemType.IsSubclassOf(typeof(WireData)))
                                            {
                                                EmitNullCheck(
                                                    delegate()
                                                    {
                                                        EmitLoad(field.field);
                                                        Emit(OpCodes.Ldloc, l);
                                                        Emit(OpCodes.Ldelem, elemType);
                                                    },
                                                    delegate()
                                                    {
                                                        EmitAddToLocalSize(
                                                            delegate()
                                                            {
                                                                EmitLoad(field.field);
                                                                Emit(OpCodes.Ldloc, l);
                                                                Emit(OpCodes.Ldelem, elemType);
                                                                if (field.wdattr.SerializeAs != null)
                                                                {
                                                                    EmitCall(OpCodes.Call, GetConversionMethod(fieldType.GetElementType(), field.wdattr.SerializeAs), null);
                                                                }
                                                                EmitCall(OpCodes.Callvirt, elemType.GetProperty("SerializedSize").GetGetMethod(), null);
                                                            });
                                                    },
                                                    null);
                                            }
                                            else
                                            {
                                                throw new Exception("unknown array size serializer: " + elemType.ToString());
                                            }
                                        },
                                        delegate(LocalBuilder l)
                                        {
                                            EmitArrayLength(field);
                                        });
                                });
                        };
                    }
                }
                else
                {
                    throw new Exception("unknown size serialization: " + fieldType.ToString());
                }
            }

            void Emit(FieldContext[] fields)
            {
                for (int i = 0; i < fields.Length; i++)
                {
                    FieldContext field = fields[i];

                    if (!field.wdattr.Serialize)
                    {
                        continue;
                    }

                    int len;
                    Action emitField = PrepareFieldForEmit(field, out len);

                    if (emitField == null)
                    {
                        EmitIfSchemaVersionSensitive(field, len);
                    }
                    else
                    {
                        EnsureHeaderCreated();

                        EmitSchemaVersionCheck(field.wdattr, emitField);
                    }

                }

                if (!hdrCreated)
                {
                    EmitConst(constLength);
                }
                else
                {
                    Emit(OpCodes.Ldloc_1);

                    if (constLength != 0)
                    {
                        EmitConst(constLength);
                        Emit(OpCodes.Add);
                    }
                }

                Emit(OpCodes.Ret);
            }

            internal static void EmitMethod(MethodBuilder builder, Type type, FieldContext[] fields)
            {
                (new SizeofSerializer(builder, type)).Emit(fields);
            }
        }

        class ToStringSerializer : SerializerBase
        {
            ToStringSerializer(MethodBuilder builder, Type type)
                : base (builder, type)
            {}

            internal static void EmitMethod(
                MethodBuilder builder,
                Type type,
                FieldContext[] fields)
            {
                (new ToStringSerializer(builder, type)).Emit(fields);
            }

            void Emit(FieldContext[] fields)
            {
                EmitMethodHeader(rootType);

                DeclareLocal(typeof(string));
                EmitConst(Convert.ToInt32(' '));
                Emit(OpCodes.Ldarg_2);
                Emit(OpCodes.Newobj, typeof(string).GetConstructor(new Type[] { typeof(char), typeof(int) }));
                Emit(OpCodes.Stloc_1);

                DeclareLocal(typeof(string));
                EmitConst(Convert.ToInt32(' '));
                Emit(OpCodes.Ldarg_2);
                EmitConst(WireData.C_INDENT);
                Emit(OpCodes.Add);
                Emit(OpCodes.Newobj, typeof(string).GetConstructor(new Type[] { typeof(char), typeof(int) }));
                Emit(OpCodes.Stloc_2);

                DeclareLocal(typeof(string));
                EmitConst(Convert.ToInt32(' '));
                Emit(OpCodes.Ldarg_2);
                EmitConst(2 * WireData.C_INDENT);
                Emit(OpCodes.Add);
                Emit(OpCodes.Newobj, typeof(string).GetConstructor(new Type[] { typeof(char), typeof(int) }));
                Emit(OpCodes.Stloc_3);

                Emit(OpCodes.Ldarg_1);
                Emit(OpCodes.Ldstr, PrettyPrintTypeName(rootType) + " {");
                EmitCall(OpCodes.Call, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                Emit(OpCodes.Pop);

                for (int i = 0; i < fields.Length; i++)
                {

                    if (!fields[i].wdattr.PrintToString)
                    {
                        continue;
                    }            

                    EmitDelegateCall(fields[i].field.Name);

                    Emit(OpCodes.Ldarg_1);
                    Emit(OpCodes.Ldloc_2);
                    EmitCall(OpCodes.Call, typeof(StringBuilder).GetMethod("Append", new Type[] { typeof(string) }), null);
                    Emit(OpCodes.Ldstr, fields[i].field.Name + "=");
                    EmitCall(OpCodes.Call, typeof(StringBuilder).GetMethod("Append", new Type[] { typeof(string) }), null);
                    EmitField(fields[i],
                        fields[i].field.FieldType,
                        LoadDelegate(fields[i].field),
                        LoadAddressDelegate(fields[i].field),
                        delegate()
                        {
                            Emit(OpCodes.Ldarg_2);
                            EmitConst(WireData.C_INDENT);
                            Emit(OpCodes.Add);
                        });
                }

                Emit(OpCodes.Ldarg_1);

                Emit(OpCodes.Ldloc_1);
                EmitCall(OpCodes.Call, typeof(StringBuilder).GetMethod("Append", new Type[] { typeof(string) }), null);
                Emit(OpCodes.Ldstr, "}");
                EmitCall(OpCodes.Call, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                Emit(OpCodes.Pop);

                Emit(OpCodes.Ret);
            }

            void EmitField(FieldContext field, Type fieldType, Action loadElem, Action loadElemAddr, Action loadIndentSize)
            {
                bool needPop = true;
                if (fieldType == typeof(string))
                {
                    if (field.wdattr.LimitString)
                    {
                        // The call to LimitString will appropriately return "= null"
                        // WireData.LimitString(field)
                        loadElem();
                        if (field.wdattr.MaskString)
                        {
                            EmitCall(OpCodes.Call, typeof(WireData).GetMethod("MaskString", new Type[] { typeof(string) }), null);
                        }
                        EmitCall(OpCodes.Call, typeof(WireData).GetMethod("LimitString", new Type[] { typeof(string) }), null);
                    }
                    else
                    {
                        Label labelExists = DefineLabel();
                        // field ?? " null"
                        loadElem();
                        Emit(OpCodes.Dup);
                        Emit(OpCodes.Brtrue_S, labelExists);
                        Emit(OpCodes.Pop);
                        Emit(OpCodes.Ldstr, " null");
                        MarkLabel(labelExists);
                        if (field.wdattr.MaskString)
                        {
                            EmitCall(OpCodes.Call, typeof(WireData).GetMethod("MaskString", new Type[] { typeof(string) }), null);
                        }
                    }

                    EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                }
                else if (fieldType.IsEnum)
                {
                    loadElem();
                    Emit(OpCodes.Box, fieldType);
                    EmitCall(OpCodes.Callvirt, typeof(object).GetMethod("ToString", Type.EmptyTypes), null);
                    if (field.wdattr.MaskString)
                    {
                        EmitCall(OpCodes.Call, typeof(WireData).GetMethod("MaskString", new Type[] { typeof(string) }), null);
                    }
                    EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                }
                else if (fieldType == typeof(DateTime))
                {
                    loadElemAddr();
                    Emit(OpCodes.Ldstr, "s");
                    EmitCall(OpCodes.Call, typeof(DateTime).GetMethod("ToString", new Type[] { typeof(string) }), null);
                    if (field.wdattr.MaskString)
                    {
                        EmitCall(OpCodes.Call, typeof(WireData).GetMethod("MaskString", new Type[] { typeof(string) }), null);
                    }
                    EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                }
                else if (fieldType == typeof(HResult))
                {
                    loadElem();

                    EmitCall(OpCodes.Call, typeof(WireData).GetMethod("GetHrName"), null);
                    if (field.wdattr.MaskString)
                    {
                        EmitCall(OpCodes.Call, typeof(WireData).GetMethod("MaskString", new Type[] { typeof(string) }), null);
                    }
                    EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                }
                // Handle structs, but not the primitive types (byte, int, etc.)  That case is handled later.
                else if (fieldType.IsValueType && !fieldType.IsPrimitive)
                {
                    // If super-cool ToString(StringBuilder, int) exists, use that.
                    MethodInfo func;

                    func = fieldType.GetMethod("ToString", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                    if (func != null)
                    {
                        loadElemAddr();
                        EmitCall(OpCodes.Callvirt, func, null);
                    }
                    else
                    {
                        // No specific ToString method, calling object.ToString()
                        loadElem();
                        Emit(OpCodes.Box, fieldType);
                        EmitCall(OpCodes.Callvirt, fieldType.GetMethod("ToString", Type.EmptyTypes), null);
                    }
                    if (field.wdattr.MaskString)
                    {
                        EmitCall(OpCodes.Call, typeof(WireData).GetMethod("MaskString", new Type[] { typeof(string) }), null);
                    }
                    EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                }
                else if (fieldType.IsSubclassOf(typeof(WireData)))
                {
                    Emit(OpCodes.Pop);
                    needPop = false;

                    EmitNullCheck(
                        loadElem,
                        delegate()
                        {
                            loadElem();
                            Emit(OpCodes.Ldarg_1);
                            loadIndentSize();
                            EmitCall(OpCodes.Callvirt, fieldType.GetMethod("ToString", new Type[] { typeof(StringBuilder), typeof(int) }), null);
                        },
                        delegate()
                        {
                            Emit(OpCodes.Ldarg_1);
                            Emit(OpCodes.Ldstr, " null");
                            EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                            Emit(OpCodes.Pop);
                        });
                }
                else if (fieldType == typeof(byte[]))
                {
                    needPop = false;

                    loadElem();
                    Emit(OpCodes.Ldarg_2);
                    EmitConst(WireData.C_INDENT);
                    Emit(OpCodes.Add);
                    EmitConst(field.wdattr.LimitString.GetType(), field.wdattr.LimitString ? 1 : 0);
                    EmitConst(field.wdattr.MaskString.GetType(), field.wdattr.MaskString ? 1 : 0);
                    EmitCall(OpCodes.Call, typeof(WireData).GetMethod("ByteArrayToString", new Type[] { typeof(StringBuilder), typeof(byte[]), typeof(int), typeof(bool), typeof(bool) }), null);
                }
                else if (fieldType.IsArray)
                {
                    needPop = false;

                    Emit(OpCodes.Pop);
                    EmitNullCheck(
                        loadElem,
                        delegate()
                        {
                            Emit(OpCodes.Ldarg_1);
                            EmitStringConcat(
                                PrettyPrintTypeName(fieldType.GetElementType()) + "[",
                                new Action(
                                    delegate()
                                    {
                                        EmitArrayLength(loadElem, true);
                                    }),
                                "] {");
                            EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                            Emit(OpCodes.Pop);

                            EmitArray(field, fieldType, loadElem);

                            // Emit closing brace
                            Emit(OpCodes.Ldarg_1);
                            Emit(OpCodes.Ldloc_2);
                            EmitCall(OpCodes.Call, typeof(StringBuilder).GetMethod("Append", new Type[] { typeof(string) }), null);
                            Emit(OpCodes.Ldstr, "}");
                            EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                            Emit(OpCodes.Pop);
                        },
                        delegate()
                        {
                            Emit(OpCodes.Ldarg_1);
                            Emit(OpCodes.Ldstr, " null");
                            EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                            Emit(OpCodes.Pop);
                        });
                }
                else if (field.wdattr.SerializeAs != null && field.wdattr.SerializeAs != fieldType)
                {
                    needPop = false;
                    EmitField(field,
                        field.wdattr.SerializeAs,
                        delegate()
                        {
                            loadElem();
                            EmitCall(OpCodes.Call, GetConversionMethod(fieldType, field.wdattr.SerializeAs), null);
                        },
                        delegate()
                        {
                            LocalBuilder ltemp = DeclareLocal(field.wdattr.SerializeAs);
                            loadElem();
                            EmitCall(OpCodes.Call, GetConversionMethod(fieldType, field.wdattr.SerializeAs), null);
                            Emit(OpCodes.Stloc, ltemp);
                            Emit(OpCodes.Ldloca, ltemp);
                        },
                        loadIndentSize);
                }
                else
                {
                    if (IsSupportedHexStringType(field, fieldType))
                    {
                        EmitStringConcatAllStrings(
                            "0x",
                            new Action(
                                delegate()
                                {
                                    EmitHexValue(field, fieldType, loadElemAddr);
                                }));

                        if (field.wdattr.MaskString)
                        {
                            EmitCall(OpCodes.Call, typeof(WireData).GetMethod("MaskString", new Type[] { typeof(string) }), null);
                        }
                        if (field.wdattr.LimitString)
                        {
                            EmitCall(OpCodes.Call, typeof(WireData).GetMethod("LimitString", new Type[] { typeof(string) }), null);
                        }
                        EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                    }
                    else if (field.wdattr.LimitString)
                    {
                        loadElemAddr();
                        EmitCall(OpCodes.Callvirt, fieldType.GetMethod("ToString", Type.EmptyTypes), null);

                        if (field.wdattr.MaskString)
                        {
                            EmitCall(OpCodes.Call, typeof(WireData).GetMethod("MaskString", new Type[] { typeof(string) }), null);
                        }
                        EmitCall(OpCodes.Call, typeof(WireData).GetMethod("LimitString", new Type[] { typeof(string) }), null);
                        EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                    }
                    else
                    {
                        MethodInfo m = typeof(StringBuilder).GetMethod("Append", new Type[] { fieldType });
                        if (m == null || (m != null && field.wdattr.MaskString))
                        {
                            loadElemAddr();

                            EmitCall(OpCodes.Callvirt, fieldType.GetMethod("ToString", Type.EmptyTypes), null);
                            if (field.wdattr.MaskString)
                            {
                                EmitCall(OpCodes.Call, typeof(WireData).GetMethod("MaskString", new Type[] { typeof(string) }), null);
                            }
                            EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", new Type[] { typeof(string) }), null);
                        }
                        else
                        {
                            loadElem();

                            EmitCall(OpCodes.Callvirt, m, null);
                            EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("AppendLine", Type.EmptyTypes), null);
                        }
                    }
                }

                if (needPop)
                {
                    Emit(OpCodes.Pop);
                }
            }

            static bool IsSupportedHexStringType(FieldContext field, Type fieldType)
            {
                return field.wdattr.HexString &&
                    (fieldType == typeof(byte) || fieldType == typeof(sbyte) ||
                    fieldType == typeof(short) || fieldType == typeof(ushort) ||
                    fieldType == typeof(int) || fieldType == typeof(uint) ||
                    fieldType == typeof(long) || fieldType == typeof(ulong));
            }

            void EmitHexValue(FieldContext field, Type fieldType, Action loadElemAddr)
            {
                string fieldFormat = null;
                if (fieldType == typeof(byte) || fieldType == typeof(sbyte))
                {
                    fieldFormat = "X2";
                }
                else if (fieldType == typeof(short) || fieldType == typeof(ushort))
                {
                    fieldFormat = "X4";
                }
                else if (fieldType == typeof(int) || fieldType == typeof(uint))
                {
                    fieldFormat = "X8";
                }
                else if (fieldType == typeof(long) || fieldType == typeof(ulong))
                {
                    fieldFormat = "X16";
                }

                loadElemAddr();
                Emit(OpCodes.Ldstr, fieldFormat);
                EmitCall(OpCodes.Callvirt, fieldType.GetMethod("ToString", new Type[] { typeof(string) }), null);
            }

            void EmitArray(FieldContext field, Type fieldType, Action loadElem)
            {
                Type elemType = fieldType.GetElementType();

                EmitIncrementalLoop(
                    delegate(LocalBuilder i)
                    {
                        Emit(OpCodes.Ldarg_1);
                        EmitStringConcat(
                            new Action(
                                delegate()
                                {
                                    Emit(OpCodes.Ldloc_3);
                                }),
                            "[",
                            new Action(
                                delegate()
                                {
                                    Emit(OpCodes.Ldloc, i);
                                    Emit(OpCodes.Box, typeof(int));
                                }),
                                "]=");
                        EmitCall(OpCodes.Callvirt, typeof(StringBuilder).GetMethod("Append", new Type[] { typeof(string) }), null);

                        EmitField(field,
                            fieldType.GetElementType(),
                            delegate()
                            {
                                loadElem();
                                Emit(OpCodes.Ldloc, i);
                                Emit(OpCodes.Ldelem, elemType);
                            },
                            delegate()
                            {
                                loadElem();
                                Emit(OpCodes.Ldloc, i);
                                Emit(OpCodes.Ldelema, elemType);
                            },
                            delegate()
                            {
                                Emit(OpCodes.Ldarg_2);
                                EmitConst(2 * WireData.C_INDENT);
                                Emit(OpCodes.Add);
                            });
                    },
                    delegate(LocalBuilder i)
                    {
                        EmitArrayLength(field);
                    });
            }
        }

        static bool IsSchemaVersionSensitive(FieldContext field)
        {
            return field.wdattr.MinSchemaVersionVal > UInt32.MinValue || field.wdattr.MaxSchemaVersionVal < UInt32.MaxValue;
        }

        // Emit the Read method
        class ReadSerializer : SerializerBase
        {
            ReadSerializer(MethodBuilder builder, Type type)
                : base(builder, type)
            { }

            void Emit(FieldContext[] fields)
            {
                EmitMethodHeader(rootType);

                // Emit the value of the UTF8Encoding that will be referenced throughout this method
                DeclareLocal(typeof(UTF8Encoding));
                Emit(OpCodes.Newobj, typeof(UTF8Encoding).GetConstructor(Type.EmptyTypes));
                Emit(OpCodes.Stloc_1);

                // Temp variable for string length comparisons
                DeclareLocal(typeof(int));

                for (int i = 0; i < fields.Length; i++)
                {
                    if (!fields[i].wdattr.Serialize)
                    {
                        continue;
                    }

                    EmitDelegateCall(rootType.Name + "." + fields[i].field.Name);

                    EmitSchemaVersionCheck(
                        fields[i].wdattr, delegate()
                        {
                            EmitField(fields[i],
                                fields[i].field.FieldType,
                                LoadDelegate(fields[i].field),
                                delegate(Action loadValue)
                                {
                                    Emit(OpCodes.Ldloc_0);
                                    loadValue();
                                    Emit(OpCodes.Stfld, fields[i].field);
                                });
                        });
                }

                Emit(OpCodes.Ret);
            }


            void EmitField(
                FieldContext field,
                Type fieldType,
                Action loadField,
                Action<Action> storeField)
            {
                EmitReadField(field, fieldType, true, loadField, storeField);
            }

            void EmitReadField(
                FieldContext field,
                Type fieldType,
                bool checkExists,
                Action loadField,
                Action<Action> storeField)
            {
                if (fieldType == typeof(byte[]))
                {
                    EmitReadBytes(field, field.field.FieldType, loadField, storeField);
                }
                else if (fieldType.IsArray)
                {
                    EmitReadArray(field, fieldType, loadField, storeField);
                }
                else if (field.wdattr.SerializeAs != null && field.wdattr.SerializeAs != fieldType)
                {
                    EmitReadField(
                        field,
                        field.wdattr.SerializeAs,
                        checkExists,
                        delegate()
                        {
                            loadField();
                            EmitCall(OpCodes.Call, GetConversionMethod(fieldType, field.wdattr.SerializeAs), null);
                        },
                        delegate(Action loadValue)
                        {
                            storeField(
                                delegate()
                                {
                                    loadValue();
                                    EmitCall(OpCodes.Call, GetConversionMethod(field.wdattr.SerializeAs, fieldType), null);
                                });
                        });
                }
                else if (fieldType == typeof(string))
                {
                    EmitReadString(field, loadField, storeField);
                }
                else if (fieldType.IsSubclassOf(typeof(WireData)))
                {
                    EmitReadWireInfo(field, fieldType, loadField, checkExists, storeField);
                }
                else if (fieldType == typeof(DateTime))
                {
                    storeField(
                        delegate()
                        {
                            EmitBinaryRead(typeof(long), null, field.wdattr.BigEndian);
                            EmitCall(OpCodes.Call, typeof(DateTime).GetMethod("FromFileTimeUtc", new Type[] { typeof(long) }), null);
                        });
                }
                else if (fieldType == typeof(Guid))
                {
                    storeField(
                        delegate()
                        {
                            EmitBinaryRead(typeof(byte[]),
                                delegate()
                                {
                                    EmitConst(16);
                                },
                                false);
                            if (field.wdattr.BigEndian)
                            {
                                EmitCall(OpCodes.Call, typeof(xonline.common.utilities2.ByteOrder).GetMethod("RevertGuidBytesInline"), null);
                            }
                            Emit(OpCodes.Newobj, typeof(Guid).GetConstructor(new Type[] { typeof(byte[]) }));
                        });
                }
                else if (fieldType.IsEnum)
                {
                    storeField(
                        delegate()
                        {
                            EmitBinaryRead(Enum.GetUnderlyingType(fieldType), null, field.wdattr.BigEndian);
                        });
                }
                else
                {
                    storeField(
                        delegate()
                        {
                            EmitBinaryRead(fieldType, null, field.wdattr.BigEndian);
                        });

                    //check range
                    if (field.wdattr != null && field.wdattr.MaxSet)
                    {
                        Label labelIsGreater = DefineLabel();

                        loadField();
                        EmitConst(typeof(long), (int)field.wdattr.Max);
                        Emit(IsUnsignedFieldType(fieldType) ? OpCodes.Ble_Un_S : OpCodes.Ble_S, labelIsGreater);
                        EmitConst(typeof(uint), unchecked((int)HResult.E_INVALIDARG));
                        EmitCall(OpCodes.Call, GetConversionMethod(typeof(uint), typeof(HResult)), null);
                        var err = String.Format("Field '{0}' has read value [{{0}}] which is greater than max value allowed [{1}]",
                                                    field.field.Name, field.wdattr.Max);
                        Emit(OpCodes.Ldstr, err);
                        EmitConst(1);
                        Emit(OpCodes.Newarr, typeof(object));
                        var arrayLocal = DeclareLocal(typeof(object[]));
                        Emit(OpCodes.Stloc, arrayLocal);
                        Emit(OpCodes.Ldloc, arrayLocal);
                        EmitZero();
                        loadField();
                        Emit(OpCodes.Box, fieldType);
                        Emit(OpCodes.Stelem_Ref);
                        Emit(OpCodes.Ldloc, arrayLocal);
                        Emit(OpCodes.Newobj, typeof(XblException).GetConstructor(new Type[] { typeof(HResult), typeof(string), typeof(object[]) }));
                        Emit(OpCodes.Throw);
                        MarkLabel(labelIsGreater);
                    }

                    if (field.wdattr != null && field.wdattr.MinSet)
                    {
                        Label labelIsLess = DefineLabel();

                        loadField();
                        EmitConst(typeof(long), (int)field.wdattr.Min);
                        Emit(IsUnsignedFieldType(fieldType) ? OpCodes.Bge_Un_S : OpCodes.Bge_S, labelIsLess);
                        EmitConst(typeof(uint), unchecked((int)HResult.E_INVALIDARG));
                        EmitCall(OpCodes.Call, GetConversionMethod(typeof(uint), typeof(HResult)), null);
                        var err = String.Format("Field '{0}' has read value [{{0}}] which is less than min value allowed [{1}]",
                                                    field.field.Name, field.wdattr.Min);
                        Emit(OpCodes.Ldstr, err);
                        EmitConst(1);
                        Emit(OpCodes.Newarr, typeof(object));
                        var arrayLocal = DeclareLocal(typeof(object[]));
                        Emit(OpCodes.Stloc, arrayLocal);
                        Emit(OpCodes.Ldloc, arrayLocal);
                        EmitZero();
                        loadField();
                        Emit(OpCodes.Box, fieldType);
                        Emit(OpCodes.Stelem_Ref);
                        Emit(OpCodes.Ldloc, arrayLocal);
                        Emit(OpCodes.Newobj, typeof(XblException).GetConstructor(new Type[] { typeof(HResult), typeof(string), typeof(object[]) }));
                        Emit(OpCodes.Throw);
                        MarkLabel(labelIsLess);
                    }

                    if (field.sizeOf != null && field.sizeOf.wdattr.ArraySize != -1)
                    {
                        Label labelRead = DefineLabel();

                        loadField();
                        EmitConst(fieldType, field.sizeOf.wdattr.ArraySize);
                        Emit(OpCodes.Beq, labelRead);
                        loadField();
                        EmitZero(fieldType);
                        Emit(OpCodes.Beq, labelRead);
                        EmitThrowException(
                            delegate()
                            {
                                EmitStringConcat(
                                    "Field '" + field.field.Name + "' has read value [",
                                    new Action(
                                        delegate()
                                        {
                                            loadField();
                                            Emit(OpCodes.Box, fieldType);
                                        }
                                    ),
                                    "] that does not match it's ArraySize [" + field.sizeOf.wdattr.ArraySize + "]");
                            });

                        MarkLabel(labelRead);
                    }
                }
            }

            // Emit IL to read a string field
            void EmitReadString(FieldContext field, Action loadField, Action<Action> storeField)
            {
                LocalBuilder bytes = DeclareLocal(typeof(byte[]));

                EmitReadBytes(field, typeof(byte[]),
                    delegate()
                    {
                        Emit(OpCodes.Ldloc, bytes);
                    },
                    delegate(Action loadValue)
                    {
                        loadValue();
                        Emit(OpCodes.Stloc, bytes);
                    });

                storeField(
                    delegate()
                    {
                        EmitUtf8Decode(
                            delegate()
                            {
                                Emit(OpCodes.Ldloc, bytes);
                            });
                    });

                // Don't qualify the SubString() operation for the fields that would by metadata have extra nulls
                // For strings, the xbox360 will send up a null string as length 1 and '\0' as the character, instead
                // of null.  So, need to skip the check until it can be determined under what conditions the console
                // will send this.
                // if (field.wdattr.NullTerminate || field.wdattr.ArraySize != -1)
                // {
                Label labelSkipTask = DefineLabel();

                loadField();
                EmitZero();
                EmitCall(OpCodes.Callvirt, typeof(string).GetMethod("IndexOf", new Type[] { typeof(char) }), null);
                Emit(OpCodes.Stloc_2);
                Emit(OpCodes.Ldloc_2);
                EmitZero();
                Emit(OpCodes.Blt_S, labelSkipTask);

                storeField(
                    delegate()
                    {
                        loadField();
                        EmitZero();
                        Emit(OpCodes.Ldloc_2);
                        EmitCall(OpCodes.Callvirt, typeof(string).GetMethod("Substring", new Type[] { typeof(int), typeof(int) }), null);
                    });

                MarkLabel(labelSkipTask);
            }
            //        }

            // Emit IL to read a byte[] field
            void EmitReadBytes(FieldContext field, Type fieldType, Action loadField, Action<Action> storeField)
            {
                storeField(
                    delegate()
                    {
                        EmitBinaryRead(fieldType, delegate()
                        {
                            EmitFieldSize(field);
                        }, field.wdattr.BigEndian);
                    });

                Label labelValidSize = DefineLabel();

                EmitArrayLength(loadField);
                EmitFieldSize(field);

                if (field.wdattr.ArraySize != -1)
                {
                    Emit(OpCodes.Beq_S, labelValidSize);
                    EmitThrowException(typeof(EndOfStreamException),
                        delegate()
                        {
                            EmitStringConcat(
                                "Unable to read " + field.wdattr.ArraySize + " bytes for field '" + field.field.Name + "' from stream, ",
                                new Action(delegate()
                                {
                                    EmitArrayLength(loadField, true);
                                }),
                                " bytes read.");
                        });
                }
                else
                {
                    Emit(OpCodes.Bge_S, labelValidSize);
                    EmitThrowException(typeof(EndOfStreamException),
                        delegate()
                        {
                            EmitStringConcat(
                                "Unable to read ",
                                new Action(delegate()
                                {
                                    EmitLoad(field.sizeParam.field);
                                    Emit(OpCodes.Box, field.sizeParam.field.FieldType);
                                }),
                                " bytes for field '" + field.field.Name + "' from stream, ",
                                new Action(delegate()
                                {
                                    EmitArrayLength(loadField, true);
                                }),
                                " bytes read.");
                        });
                }
                MarkLabel(labelValidSize);

            }

            // Emit IL to read a array field
            void EmitReadArray(FieldContext field, Type fieldType, Action loadField, Action<Action> storeField)
            {
                // Create array and store it in the field
                Type elemType = fieldType.GetElementType();

                // Initialize the array even if the param is zero.
                storeField(
                    delegate()
                    {
                        EmitFieldSize(field);
                        Emit(OpCodes.Newarr, elemType);
                    });

                // Use loop to read and store each element in the array
                EmitIncrementalLoop(
                    delegate(LocalBuilder i)
                    {
                        EmitDelegateCall(
                            delegate()
                            {
                                EmitStringConcat(
                                    field.field.DeclaringType.Name + "." + field.field.Name,
                                    "[",
                                    new Action(
                                        delegate()
                                        {
                                            Emit(OpCodes.Ldloc, i);
                                            Emit(OpCodes.Box, typeof(int));
                                        }),
                                        "]");
                            });
                        if (elemType.IsSubclassOf(typeof(WireData)))
                        {
                            EmitReadWireInfo(
                                field, elemType,
                                delegate()
                                {
                                    loadField();
                                    Emit(OpCodes.Ldloc, i);
                                    Emit(OpCodes.Ldelem_Ref);
                                },
                                false,
                                delegate(Action loadValue)
                                {
                                    loadField();
                                    Emit(OpCodes.Ldloc, i);
                                    loadValue();
                                    Emit(OpCodes.Stelem_Ref);
                                });
                        }
                        else
                        {
                            // Check to see if element load should use ref -- validation requires that
                            // SerializeAs can only be used with structs or objects (primitives don't have implicit
                            // conversion methods, so can't convert to SerializeAs class)
                            bool useRef = field.wdattr.SerializeAs != null && !elemType.IsValueType;
                            EmitReadField(
                                field,
                                elemType,
                                false,
                                delegate()
                                {
                                    loadField();
                                    Emit(OpCodes.Ldloc, i);
                                    Emit(useRef ? OpCodes.Ldelem_Ref : OpCodes.Ldelem);
                                },
                                delegate(Action loadValue)
                                {
                                    loadField();
                                    Emit(OpCodes.Ldloc, i);
                                    loadValue();
                                    if (useRef)
                                    {
                                        Emit(OpCodes.Stelem_Ref);
                                    }
                                    else
                                    {
                                        Emit(OpCodes.Stelem, elemType);
                                    }
                                });
                        }
                    },
                    delegate(LocalBuilder i)
                    {
                        EmitFieldSize(field);
                    });
            }

            // Emit IL to de-serialize a WireDataobject. The storeObject delegate is used to 
            // store the WireDataobject that was deserialized.
            void EmitReadWireInfo(
                FieldContext field,
                Type fieldType,
                Action loadObject,
                bool checkObjectExists,
                Action<Action> storeObject)
            {
                MethodInfo readMethod = fieldType.GetMethod(
                    "ReadStream",
                    BindingFlags.Public | BindingFlags.ExactBinding | BindingFlags.Instance,
                    null,
                    new Type[] { typeof(BinaryReader) },
                    new ParameterModifier[0]
                    );

                // In some cases, the value is assumed to exist, so there is no need to check and create the object.
                Label labelObjExists = DefineLabel();

                if (checkObjectExists)
                {
                    loadObject();
                    Emit(OpCodes.Dup);
                    Emit(OpCodes.Brtrue_S, labelObjExists);
                    Emit(OpCodes.Pop);
                }

                ConstructorInfo ci = fieldType.GetConstructor(Type.EmptyTypes);
                if (ci == null)
                {
                    throw new Exception(String.Format("Type {0} must have a public default (parameterless) constructor", fieldType.ToString()));
                }

                LocalBuilder lNew = DeclareLocal(fieldType);

                Emit(OpCodes.Newobj, ci);

                MarkLabel(labelObjExists);

                Emit(OpCodes.Stloc, lNew);

                Emit(OpCodes.Ldloc, lNew);
                EmitLoad(typeof(WireData).GetField("SchemaVersion"));
                Emit(OpCodes.Stfld, typeof(WireData).GetField("SchemaVersion"));

                storeObject(
                    delegate()
                    {
                        // ret = var.ReadStream(stream) ?? var;
                        Emit(OpCodes.Ldloc, lNew);
                        Emit(OpCodes.Ldarg_1);

                        EmitCall(OpCodes.Callvirt, readMethod, null);

                        Label returnExists = DefineLabel();
                        Emit(OpCodes.Dup);

                        Emit(OpCodes.Brtrue_S, returnExists);
                        Emit(OpCodes.Pop);
                        Emit(OpCodes.Ldloc, lNew);
                        MarkLabel(returnExists);
                    });
            }

            // Emit IL that pushed the size of a field on the stack. For fields with constant 
            // length, IL to push a constant will be generated. For fields with the SizeParam 
            // attribute, the field referenced by the SizeParam will be pushed and converted to 
            // an int.
            void EmitFieldSize(FieldContext field)
            {
                if (field.wdattr.ArraySize != -1)
                {
                    // Size is a constant
                    EmitConst(field.wdattr.ArraySize + (field.wdattr.NullTerminate ? 1 : 0));
                }
                else if (field.sizeParam != null)
                {
                    // Size comes from another field
                    EmitLoad(field.sizeParam.field);
                    if (field.sizeParam.field.FieldType != typeof(int))
                    {
                        EmitConvert(typeof(int));
                    }
                }
                else
                {
                    throw new Exception();
                }
            }

            // Emit IL to invoke a BinaryReader.Read* method. Which method depends on the 
            // type of the field. For calls that take a parameter (ReadBytes), the fillParam 
            // delegate will be used to generate the code that pushed the parameter on the 
            // stack.
            void EmitBinaryRead(
                Type fieldType,
                Action fillParam,
                bool byteSwap)
            {

                MethodInfo readMethod =
                    fieldType == typeof(bool) ?
                        typeof(BinaryReader).GetMethod("ReadBoolean", Type.EmptyTypes) :
                    fieldType == typeof(char) ?
                        typeof(BinaryReader).GetMethod("ReadChar", Type.EmptyTypes) :
                    fieldType == typeof(byte) ?
                        typeof(BinaryReader).GetMethod("ReadByte", Type.EmptyTypes) :
                    fieldType == typeof(sbyte) ?
                        typeof(BinaryReader).GetMethod("ReadSByte", Type.EmptyTypes) :
                    fieldType == typeof(UInt16) ?
                        typeof(BinaryReader).GetMethod("ReadUInt16", Type.EmptyTypes) :
                    fieldType == typeof(Int16) ?
                        typeof(BinaryReader).GetMethod("ReadInt16", Type.EmptyTypes) :
                    fieldType == typeof(UInt32) ?
                        typeof(BinaryReader).GetMethod("ReadUInt32", Type.EmptyTypes) :
                    fieldType == typeof(Int32) ?
                        typeof(BinaryReader).GetMethod("ReadInt32", Type.EmptyTypes) :
                    fieldType == typeof(UInt64) ?
                        typeof(BinaryReader).GetMethod("ReadUInt64", Type.EmptyTypes) :
                    fieldType == typeof(Int64) ?
                        typeof(BinaryReader).GetMethod("ReadInt64", Type.EmptyTypes) :
                    fieldType == typeof(float) ?
                        typeof(BinaryReader).GetMethod("ReadSingle", Type.EmptyTypes) :
                    fieldType == typeof(double) ?
                        typeof(BinaryReader).GetMethod("ReadDouble", Type.EmptyTypes) :
                    fieldType == typeof(decimal) ?
                        typeof(BinaryReader).GetMethod("ReadDecimal", Type.EmptyTypes) :
                    fieldType == typeof(byte[]) ?
                        typeof(BinaryReader).GetMethod("ReadBytes", new Type[] { typeof(int) }) :
                    null;

                if (readMethod == null)
                {
                    throw new Exception(
                        string.Format("Field type {0} not supported",
                                      fieldType.ToString()));
                }

                Emit(OpCodes.Ldarg_1); // BinaryReader br

                if (fillParam != null)
                {
                    fillParam();
                }

                EmitCall(OpCodes.Callvirt, readMethod, null);

                if (byteSwap)
                {
                    EmitCall(OpCodes.Call, typeof(xonline.common.utilities2.ByteOrder).GetMethod("Revert", new Type[] { fieldType }), null);
                }
            }

            internal static void EmitMethod(
                MethodBuilder builder,
                Type type,
                FieldContext[] fields)
            {
                (new ReadSerializer(builder, type)).Emit(fields);
            }
        }

        // Emit the Write method
        class WriteSerializer : SerializerBase
        {
            WriteSerializer(MethodBuilder builder, Type type)
                : base(builder, type)
            { }

            internal static void EmitMethod(
                MethodBuilder builder,
                Type type,
                FieldContext[] fields)
            {
                (new WriteSerializer(builder, type)).Emit(fields);
            }

            void Emit(FieldContext[] fields)
            {
                EmitMethodHeader(rootType);

                // Emit the value of the UTF8Encoding that will be referenced throughout this method
                DeclareLocal(typeof(UTF8Encoding));
                Emit(OpCodes.Newobj, typeof(UTF8Encoding).GetConstructor(Type.EmptyTypes));
                Emit(OpCodes.Stloc_1);

                // If we have any string fields, we need to encode them to UTF8 before we 
                // start serializing the fields.
                for (int i = 0; i < fields.Length; i++)
                {
                    if (!fields[i].wdattr.Serialize)
                    {
                        continue;
                    }

                    // Emit IL to encode a string field using UTF8 and store it in a local. The 
                    // LocalBuilder is stored in the FieldContext.encodedBlob.
                    if (fields[i].field.FieldType == typeof(string))
                    {
                        fields[i].encodedBlob = DeclareLocal(typeof(byte[]));

                        EmitNullCheck(
                            LoadDelegate(fields[i].field),
                            delegate()
                            {
                                EmitUtf8Encode(
                                    LoadDelegate(fields[i].field)
                                );
                                Emit(OpCodes.Stloc, fields[i].encodedBlob);
                            },
                            fields[i].wdattr.NullTerminate && fields[i].wdattr.ArraySize != -1 ?
                            delegate()
                            {
                                EmitZero();
                                Emit(OpCodes.Newarr, typeof(byte));
                                Emit(OpCodes.Stloc, fields[i].encodedBlob);
                            } :
                            (Action)null);
                    }
                }

                for (int i = 0; i < fields.Length; i++)
                {
                    if (!fields[i].wdattr.Serialize)
                    {
                        continue;
                    }

                    try
                    {
                        EmitSchemaVersionCheck(
                            fields[i].wdattr, delegate()
                            {
                                EmitField(
                                    fields[i],
                                    fields[i].field.FieldType,
                                    LoadDelegate(fields[i].field),
                                    LoadAddressDelegate(fields[i].field)
                                );
                            });
                    }
                    catch (Exception e)
                    {
                        throw new Exception("Unable to serialize field '" + fields[i].field.Name + "'", e);
                    }
                }

                Emit(OpCodes.Ret);
            }

            // Emit IL to serialize field
            void EmitField(
                FieldContext field,
                Type fieldType,
                Action loadField,
                Action loadFieldAddr)
            {
                if (field.encodedBlob != null)
                {
                    // This is an encoded string.
                    EmitFieldString(
                        field,
                        delegate()
                        {
                            Emit(OpCodes.Ldloc, field.encodedBlob);
                        });
                }
                else if (fieldType == typeof(byte[]))
                {
                    EmitFieldBytes(field, loadField);
                }
                else if (fieldType.IsArray)
                {
                    EmitFieldArray(field, fieldType, loadField);
                }
                else if (fieldType.IsSubclassOf(typeof(WireData)))
                {
                    EmitWireInfo(field, fieldType, loadField);
                }
                else if (fieldType == typeof(DateTime))
                {
                    EmitBinaryWrite(
                        typeof(long),
                        delegate()
                        {
                            loadFieldAddr();
                            EmitCall(OpCodes.Call, typeof(DateTime).GetMethod("ToFileTimeUtc", Type.EmptyTypes), null);
                        },
                        field.wdattr.BigEndian);
                }
                else if (fieldType == typeof(Guid))
                {
                    EmitBinaryWrite(
                        typeof(byte[]),
                        delegate()
                        {
                            loadFieldAddr();
                            EmitCall(OpCodes.Call, typeof(Guid).GetMethod("ToByteArray", Type.EmptyTypes), null);
                            if (field.wdattr.BigEndian)
                            {
                                EmitCall(OpCodes.Call, typeof(xonline.common.utilities2.ByteOrder).GetMethod("RevertGuidBytesInline"), null);
                            }
                        },
                        false);
                }
                else if (field.sizeOf != null)
                {
                    EmitFieldArrayLen(field);
                }
                else if (fieldType.IsEnum)
                {
                    EmitBinaryWrite(Enum.GetUnderlyingType(fieldType), loadField, field.wdattr.BigEndian);
                }
                else if (field.wdattr.SerializeAs != null && field.wdattr.SerializeAs != fieldType)
                {
                    EmitField(
                        field,
                        field.wdattr.SerializeAs,
                        delegate()
                        {
                            loadField();
                            EmitCall(OpCodes.Call, GetConversionMethod(fieldType, field.wdattr.SerializeAs), null);
                        },
                        delegate()
                        {
                            LocalBuilder ltemp = DeclareLocal(field.wdattr.SerializeAs);
                            loadField();
                            EmitCall(OpCodes.Call, GetConversionMethod(fieldType, field.wdattr.SerializeAs), null);
                            Emit(OpCodes.Stloc, ltemp);
                            Emit(OpCodes.Ldloca, ltemp);
                        });
                }
                else
                {
                    EmitBinaryWrite(fieldType, loadField, field.wdattr.BigEndian);
                }
            }

            // Emit IL to serialize a WireDataobject. The loadObject delegate is used to 
            // push the WireDataobject to be serialized on the stack.
            void EmitWireInfo(FieldContext field, Type fieldType, Action loadObject)
            {
                MethodInfo writeMethod = fieldType.GetMethod(
                    "WriteStream",
                    BindingFlags.Public | BindingFlags.ExactBinding | BindingFlags.Instance,
                    null,
                    new Type[] { typeof(BinaryWriter) },
                    null
                    );


                Label labelObjExists = DefineLabel();

                loadObject();
                Emit(OpCodes.Brtrue, labelObjExists);
                EmitThrowException("Cannot deserialize null WireData field '" + field.field.Name + "'");
                //EmitThrowValidationException(WireData.ValidationExceptionEnum.WriteNullWireDataField, field.field.Name);


                MarkLabel(labelObjExists);

                LocalBuilder ltemp = null;

                loadObject();
                if (field.wdattr.SerializeAs != null)
                {
                    ltemp = DeclareLocal(fieldType);
                    Emit(OpCodes.Stloc, ltemp);
                    Emit(OpCodes.Ldloc, ltemp);
                }
                
                EmitLoad(typeof(WireData).GetField("SchemaVersion"));
                Emit(OpCodes.Stfld, typeof(WireData).GetField("SchemaVersion"));

                if (field.wdattr.SerializeAs != null)
                {
                    Emit(OpCodes.Ldloc, ltemp);
                }
                else
                {
                    loadObject();
                }

                Emit(OpCodes.Ldarg_1);

                EmitCall(OpCodes.Callvirt, writeMethod, null);
            }

            // Emit IL to serialize a array field
            void EmitFieldArray(FieldContext field, Type fieldType, Action loadField)
            {
                Type elemType = fieldType.GetElementType();

                Label labelSkipWrite = DefineLabel();

                EmitLoad(field.field);
                Emit(OpCodes.Brfalse, labelSkipWrite);

                EmitValidateArraySize(field, elemType, loadField);

                EmitIncrementalLoop(
                    delegate(LocalBuilder i)
                    {
                        EmitField(
                            field,
                            elemType,
                            delegate()
                            {
                                // Load element of field on the stack
                                loadField();
                                Emit(OpCodes.Ldloc, i);
                                Emit(OpCodes.Ldelem, elemType);
                            },
                            delegate()
                            {
                                // Load element of field on the stack
                                loadField();
                                Emit(OpCodes.Ldloc, i);
                                Emit(OpCodes.Ldelema, elemType);
                            });
                    },
                    delegate(LocalBuilder i)
                    {
                        // Load size of array on the stack to be compared against the loop 
                        // index
                        EmitArrayLength(loadField);
                    }
                );

                if (field.wdattr.ArraySize != -1)
                {
                    if (elemType.IsSubclassOf(typeof(WireData)) ||
                        (field.wdattr.SerializeAs != null && field.wdattr.SerializeAs.IsSubclassOf(typeof(WireData))))
                    {
                        Label labelEndThrow = DefineLabel();
                        Emit(OpCodes.Br, labelEndThrow);
                        MarkLabel(labelSkipWrite);

                        EmitThrowException("Cannot serialize null wiredata field '" + field.field.Name + "'");
                        MarkLabel(labelEndThrow);
                    }
                    else
                    {
                        Label labelManualSize = DefineLabel();

                        MarkLabel(labelSkipWrite);
                        Emit(OpCodes.Ldloc_0);
                        Emit(OpCodes.Call, typeof(WireData).GetMethod("get_ManualArraySize", BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance));
                        Emit(OpCodes.Brtrue, labelManualSize);

                        // Emit the rest of the values if necessary
                        EmitIncrementalLoop(
                            delegate(LocalBuilder i)
                            {
                                EmitField(
                                    field,
                                    field.wdattr.SerializeAs ?? elemType,
                                    delegate()
                                    {
                                        EmitZero(field.wdattr.SerializeAs ?? elemType, false);
                                    },
                                    delegate()
                                    {
                                        EmitZero(field.wdattr.SerializeAs ?? elemType, true);
                                    });
                            },
                            delegate(LocalBuilder i)
                            {
                                Label labelNullArray = DefineLabel();
                                Label labelNullArrayEnd = DefineLabel();
                                EmitConst(field.wdattr.ArraySize);
                                loadField();
                                Emit(OpCodes.Brfalse, labelNullArray);
                                EmitArrayLength(loadField);
                                Emit(OpCodes.Br, labelNullArrayEnd);
                                MarkLabel(labelNullArray);
                                EmitZero();
                                MarkLabel(labelNullArrayEnd);
                                Emit(OpCodes.Sub);
                            }
                        );

                        MarkLabel(labelManualSize);
                    }
                }
                else
                {
                    MarkLabel(labelSkipWrite);
                }
            }

            void EmitFieldArrayLen(FieldContext field)
            {
                // If manual array size is set, just write the field directly, else write the stated values.

                Label labelElse = DefineLabel();
                Label labelEndIf = DefineLabel();

                Emit(OpCodes.Ldloc_0);
                Emit(OpCodes.Call, typeof(WireData).GetMethod("get_ManualArraySize", BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance));
                Emit(OpCodes.Brfalse, labelElse);

                EmitBinaryWrite(
                    field.field.FieldType,
                    LoadDelegate(field.field),
                    field.wdattr.BigEndian);

                Emit(OpCodes.Br, labelEndIf);
                MarkLabel(labelElse);
                // This is a string length parameter, emit the actual length of the array or this field if ManualArraySize is false
                // Need to emit the length of the item the field refers to at this point.

                EmitNullCheck(
                    // Loads field
                    delegate()
                    {
                        // Load the relevent object to check if the object is null
                        if (field.sizeOf.encodedBlob == null)
                        {
                            // This is a non-string array.
                            EmitLoad(field.sizeOf.field);
                        }
                        else
                        {
                            // Get the array that was loaded by the string.
                            Emit(OpCodes.Ldloc, field.sizeOf.encodedBlob);
                        }
                    },
                    // IsNotNull
                    delegate()
                    {
                        EmitBinaryWrite(
                            field.field.FieldType,
                            delegate()
                            {
                                if (field.sizeOf.wdattr.ArraySize == -1)
                                {
                                    // If the object is not null, then get the length
                                    if (field.sizeOf.encodedBlob == null)
                                    {
                                        // This is a non-string array.
                                        EmitLoad(field.sizeOf.field);
                                    }
                                    else
                                    {
                                        // Get the array that was loaded by the string.
                                        Emit(OpCodes.Ldloc, field.sizeOf.encodedBlob);
                                    }

                                    Emit(OpCodes.Ldlen);

                                    // This is to set as a default value assuming the object is null.
                                    // If the type is a string, and the NullTerminate is true, then start with
                                    // a default value of 1.
                                    if (field.sizeOf.encodedBlob != null && field.sizeOf.wdattr.NullTerminate)
                                    {
                                        EmitConst(1);

                                        // Since there actually is a length, add this to the initial
                                        // default value
                                        Emit(OpCodes.Add);
                                    }
                                }
                                else
                                {
                                    // The array will be a fixed size, so just emit that.
                                    EmitConst(field.sizeOf.wdattr.ArraySize);
                                }

                                if (field.field.FieldType != typeof(int))
                                {
                                    EmitClassConvert(typeof(int), field.field.FieldType);
                                }
                            },
                            field.wdattr.BigEndian);
                    },
                    // IsNull
                    delegate()
                    {

                        EmitBinaryWrite(
                            field.field.FieldType,
                            delegate()
                            {
                                EmitZero(field.field.FieldType);
                            },
                            false);
                    });

                MarkLabel(labelEndIf);
            }

            void EmitFieldBytes(
                FieldContext field,
                Action loadField)
            {
                Label labelSkipTask = DefineLabel();

                // Skip emit if the length of the byte array is not greater than 0
                loadField();
                Emit(OpCodes.Brfalse, labelSkipTask);

                EmitArrayLength(loadField);
                EmitZero();
                Emit(OpCodes.Ble, labelSkipTask);

                EmitValidateArraySize(field, typeof(byte), loadField);

                EmitBinaryWrite(typeof(byte[]), loadField, field.wdattr.BigEndian);

                MarkLabel(labelSkipTask);

                EmitFieldBytesEmptyElements(field, loadField);
            }

            // Emit IL to generate call to BinaryWriter.Write(*). The method used will depend 
            // on the type of the field to serialize. The loadField delegate will be used to 
            // push the field on the stack.
            void EmitBinaryWrite(
                Type dataType,
                Action loadField,
                bool byteSwap)
            {

                Emit(OpCodes.Ldarg_1); // BinaryWriter bw
                loadField();

                if (byteSwap)
                {
                    EmitCall(OpCodes.Call, typeof(xonline.common.utilities2.ByteOrder).GetMethod("Revert", new Type[] { dataType }), null);
                }

                EmitCall(
                    OpCodes.Callvirt,
                    typeof(BinaryWriter).GetMethod("Write", new Type[] { dataType }),
                    null);
            }

            // Emit IL to generate call to BinaryWriter.Write(*) for encoded strings.
            void EmitFieldString(
                FieldContext field,
                Action loadField)
            {
                EmitNullCheck(
                    loadField,
                    delegate()
                    {
                        Label labelSkipWrite = DefineLabel();

                        EmitArrayLength(loadField);
                        EmitZero();
                        Emit(OpCodes.Ble, labelSkipWrite);

                        EmitValidateArraySize(field, typeof(byte), loadField);

                        EmitBinaryWrite(typeof(byte[]), loadField, field.wdattr.BigEndian);

                        MarkLabel(labelSkipWrite);

                        if (field.wdattr.NullTerminate)
                        {
                            // Load the null terminating zero if the attributes require null termination
                            EmitBinaryWrite(
                                typeof(byte),
                                delegate()
                                {
                                    EmitZero(typeof(byte));
                                },
                                false);
                        }
                    },
                    null);

                EmitFieldBytesEmptyElements(field, loadField);
            }

            void EmitFieldBytesEmptyElements(FieldContext field, Action loadField)
            {
                // Make sure to emit rest of length if required.
                if (field.wdattr.ArraySize != -1)
                {
                    Label labelManualSize = DefineLabel();

                    Emit(OpCodes.Ldloc_0);
                    Emit(OpCodes.Call, typeof(WireData).GetMethod("get_ManualArraySize", BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance));
                    Emit(OpCodes.Brtrue, labelManualSize);

                    Label labelDoBody = DefineLabel();
                    loadField();
                    Emit(OpCodes.Brfalse, labelDoBody);

                    EmitArrayLength(loadField);
                    EmitConst(field.wdattr.ArraySize);
                    Emit(OpCodes.Bge, labelManualSize);

                    MarkLabel(labelDoBody);
                    Label labelNullArray = DefineLabel();
                    Label labelNullArrayEnd = DefineLabel();
                    Emit(OpCodes.Ldarg_1); // BinaryWriter bw
                    EmitConst(field.wdattr.ArraySize);
                    loadField();
                    Emit(OpCodes.Brfalse, labelNullArray);
                    EmitArrayLength(loadField);
                    Emit(OpCodes.Br, labelNullArrayEnd);
                    MarkLabel(labelNullArray);
                    EmitZero();
                    MarkLabel(labelNullArrayEnd);
                    Emit(OpCodes.Sub);
                    Emit(OpCodes.Newarr, typeof(byte));
                    EmitCall(
                        OpCodes.Callvirt,
                        typeof(BinaryWriter).GetMethod("Write", new Type[] { typeof(byte[]) }),
                        null);

                    MarkLabel(labelManualSize);
                }
            }

            void EmitValidateArraySize(FieldContext field, Type elemType, Action loadField)
            {
                if (field.wdattr.ArraySize != -1)
                {
                    Label labelSkip = DefineLabel();
                    string message;

                    Emit(OpCodes.Ldloc_0);
                    Emit(OpCodes.Call, typeof(WireData).GetMethod("get_ManualArraySize", BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance));
                    Emit(OpCodes.Brtrue, labelSkip);
                    EmitArrayLength(loadField);
                    EmitConst(field.wdattr.ArraySize);
                    if (elemType.IsSubclassOf(typeof(WireData)) ||
                        (field.wdattr.SerializeAs != null && field.wdattr.SerializeAs.IsSubclassOf(typeof(WireData))))
                    {
                        Emit(OpCodes.Beq, labelSkip);
                        message = "a differing number of elements to it's ArraySize [" + field.wdattr.ArraySize + "]";
                    }
                    else
                    {
                        Emit(OpCodes.Ble, labelSkip);
                        message = "too many items for it's ArraySize [" + field.wdattr.ArraySize + "]";
                    }

                    EmitThrowException(
                        delegate()
                        {
                            EmitStringConcat(
                                "Field '" + field.field.Name + "' contains [",
                                new Action(
                                    delegate
                                    {
                                        EmitArrayLength(loadField, true);
                                    }),
                                "] elements, " + message);
                        });
                    MarkLabel(labelSkip);
                }
            }
        }

        static void EmitMethodValidate(MethodBuilder validateBdr, Type type, FieldContext[] ignored)
        {
            SerializerBase wdgen = new SerializerBase(validateBdr, type);
            object[] attrs = type.GetCustomAttributes(typeof(WireInfoAttribute), false);

            if (attrs.Length == 1)
            {
                WireInfoAttribute wdattr = (WireInfoAttribute)attrs[0];
                if (wdattr.MinSchemaVersionVal > UInt32.MinValue || wdattr.MaxSchemaVersionVal < UInt32.MaxValue)
                {
                    wdgen.EmitMethodHeader(type);
                    wdgen.EmitSchemaVersionCheck(
                        wdattr,
                        delegate()
                        {
                            // If the version checks out, then return
                            wdgen.Emit(OpCodes.Ret);
                        });
                    wdgen.EmitConst(typeof(uint), unchecked((int)HResult.XONLINE_E_UNSUPPORTED_METHOD));
                    wdgen.EmitCall(OpCodes.Call, GetConversionMethod(typeof(uint), typeof(HResult)), null);
                    wdgen.EmitConst(typeof(uint), unchecked((int)XEvent.Id.COMMON_HACK_81));
                    wdgen.EmitStringConcatAllStrings(
                        "WireData Request SchemaVersion ",
                        new Action(
                            delegate()
                            {
                                wdgen.EmitLoad(typeof(WireData).GetField("SchemaVersion"));
                                wdgen.EmitCall(OpCodes.Call, typeof(WireInfoAttribute).GetMethod("VersionToString"), null);
                            }),
                        " not allowed: " + type.ToString());
                    wdgen.Emit(OpCodes.Newobj, typeof(XRLException).GetConstructor(new Type[] { typeof(HResult), typeof(XEvent.Id), typeof(string) }));
                    wdgen.Emit(OpCodes.Throw);
                }
                else
                {
                    // No schema version specific fields in the attribute, nothing to do.
                    wdgen.Emit(OpCodes.Ret);
                }
            }
            else
            {
                // if there is no attribute (since the attribute can only exist once) then there is no
                // restriction on version, and everything is valid
                wdgen.Emit(OpCodes.Ret);
            }

        }

    }
}
