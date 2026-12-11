using System;
using System.Reflection;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.IO;

using DeterministicRandom = ServerTestFramework.STFLive.Utilities.DeterministicRandom;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// An exception in the FuzzDataAttribute space.
    /// </summary>
    public class FuzzDataAttributeException : Exception
    {
        /// <summary>
        /// Creates a new exception with the given message.
        /// </summary>
        /// <param name="message">A message which describes the error.</param>
        public FuzzDataAttributeException (string message) : base(message) { }

        /// <summary>
        /// Creates a new exception with the given message and type.
        /// </summary>
        /// <param name="message">A message which describes the error.</param>
        /// <param name="t">The type that caused the error.</param>
        public FuzzDataAttributeException (string message, Type t) : base(t.ToString() + " :: " + message) { }

        /// <summary>
        /// Creates a new exception with the given message and type.
        /// </summary>
        /// <param name="message">A message which describes the error.</param>
        /// <param name="t">The type that caused the error.</param>
        /// <param name="e">The inner exception.</param>
        public FuzzDataAttributeException (string message, Type t, Exception e) : 
            base(t.ToString() + " :: " + message, e) { }
    }

    /// <summary>
    /// Attribute for marking fields and classes for fuzzing.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple=false, Inherited=true)]
    public class FuzzDataAttribute : Attribute
    {
        #region Attribute Fields

        /// <summary>Used to turn fuzzing on and off.</summary>
        public bool Fuzz = true;

        /// <summary>The chance that a given field will be fuzzed.</summary>
        public double Probability = 1.0;

        /// <summary>
        /// If true, this field will be fuzzed using a recorded or given seed value, and the iterations tracked.
        /// Useful for recreating past events.  See RandomSeed.
        /// </summary>
        public bool Deterministic = false;

        /// <summary>
        /// If Deterministic is true and RandomSeed is non-negative, this value will be used as the seed for the 
        /// random number generator.
        /// </summary>
        public int RandomSeed = -1;

        /// <summary>
        /// If true, the field will simply be filled with random bytes.
        /// </summary>
        public bool RandomBytes = false;

        #region Field Update Functions

        /// <summary>
        /// Sets up the deterministic random as requested.
        /// </summary>
        /// <param name="isDeterministic">The value to change Deterministic to.</param>
        /// <param name="seed">The value to change RandomSeed to.</param>
        /// <remarks>
        /// Would have done it in a property, but Attributes need fields.
        /// </remarks>
        public void SetDeterminism (bool isDeterministic, int seed)
        {
            if (Deterministic != isDeterministic)
            {
                Deterministic = isDeterministic;
                DetRandom = (Deterministic ? new DeterministicRandom(seed) : null);
            }

            if (RandomSeed != seed)
            {
                RandomSeed = seed;
                DetRandom.Seed = seed;
            }
        }

        #endregion

        #endregion

        #region Properties

        #region NonPublic

        /// <summary>
        /// Contains the name/value pairs passed in to the attribute.
        /// </summary>
        protected Dictionary<string, object> _Properties = null;

        /// <summary>
        /// Gets the name/value pairs passed in to the attribute.
        /// </summary>
        internal Dictionary<string, object> Properties
        {
            get
            {
                return _Properties;
            }
        }

        /// <summary>
        /// The deterministic random number generator, if one is requested.
        /// </summary>
        protected DeterministicRandom DetRandom = null;

        /// <summary>
        /// A custom serializer writes an object to a stream using the provided writer.
        /// </summary>
        /// <param name="writer">The writer to write with.</param>
        /// <param name="obj">The object to write.</param>
        protected delegate void CustomSerializer (BinaryWriter writer, object obj);

        /// <summary>
        /// Serialization function used to write objects in the standard method.
        /// Change it if custom serialization is needed, otherwise the default is WireData.BinaryWriteValue.
        /// </summary>
        protected CustomSerializer StandardSerializer = new CustomSerializer(WireData.BinaryWriteValue);

        /// <summary>
        /// Serialization function used to write random bytes.
        /// The default is InefficientRandomBytesWriter;
        /// </summary>
        protected CustomSerializer RandomByteSerializer = null;

        #endregion

        #region Public

        /// <summary>
        /// If not null, contains the fully typed attribute.
        /// </summary>
        private FuzzDataAttribute _actual = null;

        /// <summary>
        /// The fully typed <c>FuzzDataAttribute</c>.
        /// </summary>
        public FuzzDataAttribute Actual
        {
            get
            {
                return (_actual == null ? this : _actual);
            }
        }

        /// <summary>
        /// Cache for holding the list of fields for each type derived from FuzzFieldAttribute.
        /// </summary>
        private static Dictionary<Type, FieldInfo[]> FuzzFieldCache = new Dictionary<Type, FieldInfo[]>();

        /// <summary>
        /// Returns the FieldInfo from the fuzzFieldCache. If
        /// it doesn't exist, it will add it and then return it.
        /// </summary>
        public FieldInfo[] Fields
        {
            get
            {
                lock (FuzzFieldCache)
                {
                    Type fieldType = this.GetType();
                    if (FuzzFieldCache.ContainsKey(fieldType))
                    {
                        return FuzzFieldCache[fieldType];
                    }
                    else // Add the new FieldInfo[] and return that.
                    {
                        FieldInfo[] fields = fieldType.GetFields();
                        FuzzFieldCache[fieldType] = fields;
                        return fields;
                    }
                }
            }
        }
        

        #endregion

        #endregion

        #region Constructors

        /// <summary>
        /// Static constructor loads type associations.  Still safe to call SearchAllAssemblies again.
        /// </summary>
        static FuzzDataAttribute ()
        {
            SearchAllAssemblies();
        }

        /// <summary>
        /// Creates a new instance of the class using the defaults.
        /// </summary>
        public FuzzDataAttribute ()
        {
            ConstructorCommon();
        }

        /// <summary>
        /// Creates a new instance of the class using the given value for Fuzz.
        /// </summary>
        /// <param name="fuzz">The value to set Fuzz to initially.</param>
        public FuzzDataAttribute (bool fuzz)
        {
            Fuzz = fuzz;
            ConstructorCommon();
        }

        /// <summary>
        /// Creates a new instance, using the list of name/value pairs.
        /// </summary>
        /// <param name="objs">A list of name/value pairs that will be propagated to the appropriate class.</param>
        public FuzzDataAttribute (params object[] objs)
        {
            if (objs.Length % 2 != 0)
            {
                throw new ArgumentException("The properties passed in must be name/value pairs.", "objs");
            }

            if (objs.Length > 0)
            {
                _Properties = new Dictionary<string, object>(objs.Length / 2);
            }

            // we have pairs, and at least one
            for (int i = 0; i < objs.Length; i += 2)
            {
                string name = objs[i] as string;
                if (name == null)
                {
                    throw new ArgumentException("The names of the properties must be strings.", "objs");
                }

                if (_Properties.ContainsKey(name))
                {
                    throw new ArgumentException("The names of the properties must be unique ('" + name + 
                        "' was repeated).", "objs");
                }

                _Properties.Add(name, objs[i + 1]);
            }

            ConstructorCommon();
        }

        /// <summary>
        /// All constructors should call this.
        /// </summary>
        private void ConstructorCommon ()
        {
            if (Deterministic)
            {
                if (RandomSeed >= 0)
                {
                    DetRandom = new DeterministicRandom(RandomSeed);
                }
                else
                {
                    DetRandom = new DeterministicRandom();
                }
            }

            RandomByteSerializer = new CustomSerializer(InefficientRandomBytesWriter);
        }

        #endregion

        #region Fuzz Type Registration

        #region NonPublic

        /// <summary>
        /// The mapping from field types to FuzzDataAttribute derived classes.
        /// </summary>
        private static Dictionary<Type, Type> _factory_map = null;
        private static ReaderWriterLock _factory_map_lock = new ReaderWriterLock();

        /// <summary>
        /// Maps a field type to a FuzzDataAttribute type.
        /// </summary>
        /// <param name="t">The field type to map.</param>
        /// <returns>The FuzzDataAttribute type</returns>
        protected static Type MapFieldType (Type t)
        {
            // special case for arrays and strings
            if (t.IsArray || t == typeof(string))
            {
                return typeof(FuzzArrayAttribute);
            }

            try
            {
                _factory_map_lock.AcquireReaderLock(10);

                if (_factory_map == null)
                {
                    return typeof(FuzzDataAttribute);
                }

                if (_factory_map.ContainsKey(t))
                {
                    return _factory_map[t];
                }
                else
                {
                    // this method only gives the first ancestor match, may need to consider getting the closest
                    // ancestor as C# will always have exactly 1 closest
                    foreach (Type keyType in _factory_map.Keys)
                    {
                        if (t.IsSubclassOf(keyType))
                        {
                            return _factory_map[keyType];
                        }
                    }
                }

                // default
                return typeof(FuzzDataAttribute);
            }
            finally
            {
                // making it here means we acquired the lock
                _factory_map_lock.ReleaseReaderLock();
            }
        }

        /// <summary>
        /// Specializes a generic type with the param type.
        /// </summary>
        /// <param name="generic">The generic type to specialize.</param>
        /// <param name="param">The type to specialize by.</param>
        /// <returns>The type specialized with the param.</returns>
        private static Type SpecializeGenericType (Type generic, Type param)
        {
            if (generic.GetGenericArguments().Length > 1)
            {
                throw new FuzzDataAttributeException("Cannot have more than one generic parameter.", generic);
            }

            Type[] arr = new Type[1] { param };

            return generic.MakeGenericType(arr);
        }

        /// <summary>
        /// Invokes the default constructor on the given type.
        /// </summary>
        /// <param name="t">The type to construct.</param>
        /// <returns>An object of the given type.</returns>
        private static object InvokeDefaultConstructor (Type t)
        {
            return t.InvokeMember(null, BindingFlags.CreateInstance | BindingFlags.DeclaredOnly |
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, null,
                new object[] { });
        }

        /// <summary>
        /// Associates an array of types with an attribute type.
        /// </summary>
        /// <param name="associates">The types that can be fuzzed by the attribute.</param>
        /// <param name="t">The attribute type to associate.</param>
        private static void AssociateTypesToAttribute (Type[] associates, Type t)
        {
            if (associates == null)
            {
                return;
            }

            try
            {
                _factory_map_lock.AcquireWriterLock(10);

                if (_factory_map == null)
                {
                    _factory_map = new Dictionary<Type, Type>();
                }

                foreach (Type assoc in associates)
                {
                    if (_factory_map.ContainsKey(assoc))
                    {
                        // allow a subclass of the one that is there to override
                        if (t.IsSubclassOf(_factory_map[assoc]))
                        {
                            _factory_map[assoc] = t;
                        }
                        // if a superclass (or repeat) of the one that is there comes later, don't throw
                        else if (! t.IsAssignableFrom(_factory_map[assoc]))
                        {
                            throw new FuzzDataAttributeException("Fuzz types collision: Type '" +
                                _factory_map[assoc].ToString() + "' already claimed '" + assoc.ToString() + "'.", t);
                        }
                    }
                    else
                    {
                        _factory_map.Add(assoc, t);
                    }
                }
            }
            finally
            {
                _factory_map_lock.ReleaseWriterLock();
            }
        }

        #endregion

        #region Public

        /// <summary>
        /// Searches all loaded assemblies for classes derived from <c>FuzzDataAttribute</c>.
        /// </summary>
        public static void SearchAllAssemblies ()
        {
            Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();

            foreach (Assembly asm in asms)
            {
                SearchAssembly(asm);
            }
        }

        /// <summary>
        /// Searches a specific assembly for classes derived from <c>FuzzDataAttribute</c>.
        /// </summary>
        /// <param name="asm">The assembly to search.</param>
        public static void SearchAssembly (Assembly asm)
        {
            List<Type> types = ReflectionUtils.GetDerivedTypes(asm, typeof(FuzzDataAttribute));

            foreach (Type t in types)
            {
                Type[] associates = null;

                // create an instance of the object, uses the default constructor
                object inst = null;

                try
                {
                    inst = InvokeDefaultConstructor(t);
                }
                catch (Exception e)
                {
                    throw new FuzzDataAttributeException("Error creating instance of type.", t, e);
                }

                try
                {
                    associates = ((FuzzDataAttribute) inst).GetFuzzTypes();
                }
                catch (Exception e)
                {
                    throw new FuzzDataAttributeException("Error calling GetFuzzTypes on instance.", t, e);
                }

                AssociateTypesToAttribute(associates, t);
            }
        }

        /// <summary>
        /// Attempts to create an attribute that is specialized for the given type.
        /// </summary>
        /// <param name="t">The type to specialize for.</param>
        public void BindType (Type t)
        {
            Type this_type = this.GetType();
            Type attr_type = MapFieldType(t);

            // if we aren't IsAssignableFrom, we need to change the bound type
            if (! attr_type.IsAssignableFrom(this_type))
            {
                try
                {
                    _actual = (FuzzDataAttribute) InvokeDefaultConstructor(attr_type);
                }
                catch (Exception e)
                {
                    throw new FuzzDataAttributeException("Error creating instance of type.", attr_type, e);
                }

                _actual.InheritProperties(this);
            }

            // for arrays and strings, we need to set up the element fuzzer
            if (typeof(FuzzArrayAttribute).IsAssignableFrom(attr_type))
            {
                Type elem_type = MapFieldType(t.IsArray ? t.GetElementType() : typeof(char));

                FuzzDataAttribute elem_attr = null;

                try
                {
                    elem_attr = (FuzzDataAttribute) InvokeDefaultConstructor(elem_type);
                }
                catch (Exception e)
                {
                    throw new FuzzDataAttributeException("Error creating instance of type.", elem_type, e);
                }

                (Actual as FuzzArrayAttribute).SetElementFuzz(elem_attr);
            }
        }

        #endregion

        #endregion

        #region Public Virtual (for override)

        /// <summary>
        /// Gets an array of types that this attribute can fuzz.
        /// </summary>
        /// <returns>An array of types that this attribute can fuzz.</returns>
        /// <remarks>
        /// This function should be static for the type, but C# does not support static functions in an interface.
        /// 
        /// For a generic type, this function will be called by specializing the generic using object and 
        /// calling through that type. Thus, GetFuzzTypes should be invariant by specialization.
        /// </remarks>
        public virtual Type[] GetFuzzTypes () { return Type.EmptyTypes; }

        /// <summary>
        /// Called when creating a more specific instance of a <c>FuzzDataAttribute</c>.
        /// </summary>
        /// <param name="fuzzAttr">The attribute to inherit properties from.</param>
        /// <example>
        /// Below is an example of how to implement the function properly:
        /// <code>
        /// class FooFuzzAttribute : FuzzDataAttribute
        /// {
        /// ...
        /// public override void InheritProperties (FuzzDataAttribute fuzzAttr)
        /// {
        ///     base.InheritProperties(fuzzAttr);
        /// 
        ///     FooFuzzAttribute fooFuzzAttr = fuzzAttr as FooFuzzAttribute;
        ///     if (fooFuzzAttr != null)
        ///     {
        ///         this.FooProperty = fooFuzzAttr.FooProperty;
        ///         ...
        ///     }
        /// 
        ///     if (fuzzAttr.Properties != null)
        ///     {
        ///         if (fuzzAttr.Properties.ContainsKey("FooProperty"))
        ///         {
        ///             this.FooProperty = (FooType) fuzzAttr.Properties["FooProperty"];
        ///         }
        ///         ...
        ///     }
        /// }
        /// ...
        /// }
        /// </code>
        /// </example>
        public virtual void InheritProperties (FuzzDataAttribute fuzzAttr)
        {
            this.Fuzz = fuzzAttr.Fuzz;
            this.Probability = fuzzAttr.Probability;
            this.Deterministic = fuzzAttr.Deterministic;
            this.RandomSeed = fuzzAttr.RandomSeed;
            this.RandomBytes = fuzzAttr.RandomBytes;

            ConstructorCommon();
        }

        /// <summary>
        /// Writes the object to the writer, possibly fuzzes the written value, but does not change it.
        /// </summary>
        /// <param name="bw">The destination to write to.</param>
        /// <param name="obj">The object to fuzz.</param>
        /// <returns>
        /// True if the object was fuzzed when writing; false if not.
        /// </returns>
        /// <remarks>
        /// This is the public face of fuzzing, it guarantees that the base class is respected and takes the
        /// burden of always checking it off of derived classes.
        /// </remarks>
        public bool FuzzWrite (BinaryWriter bw, object obj)
        {
            if (! FuzzCheck())
            {
                StandardSerializer(bw, obj);
                return false;
            }

            if (RandomBytes)
            {
                RandomByteSerializer(bw, obj);
            }
            else
            {
                FuzzWriteInternal(bw, obj);
            }

            return true;
        }

        /// <summary>
        /// Writes the object to the writer, possibly fuzzes the written value, but does not change it.
        /// The default implementation simply writes with no fuzzing.
        /// </summary>
        /// <param name="bw">The destination to write to.</param>
        /// <param name="obj">The object to fuzz.</param>
        protected virtual void FuzzWriteInternal (BinaryWriter bw, object obj)
        {
            StandardSerializer(bw, obj);
        }

        #endregion

        #region Helpful

        /// <summary>
        /// A thread static random number generator, we will assume that it is thread safe due to this.
        /// </summary>
        [ThreadStatic]
        private static Random _staRandom;

        /// <summary>
        /// Gets the thread static random number generator.
        /// </summary>
        protected static Random StaRandom
        {
            get
            {
                if (_staRandom == null)
                {
                    _staRandom = new Random((int) DateTime.Now.Ticks);
                }

                return _staRandom;
            }
        }

        /// <summary>
        /// Gets a random double from the correct source.
        /// </summary>
        /// <returns>A random double.</returns>
        protected double NextDouble ()
        {
            return (DetRandom != null ? DetRandom.NextDouble() : StaRandom.NextDouble());
        }

        /// <summary>
        /// Fills the given array with random bytes.
        /// </summary>
        /// <param name="bytes">The array to fill with random bytes.</param>
        protected void NextBytes (byte[] bytes)
        {
            if (DetRandom != null)
            {
                DetRandom.NextBytes(bytes);
            }
            else
            {
                StaRandom.NextBytes(bytes);
            }
        }

        /// <summary>
        /// Uses NextDouble to get a boolean value based on the probability given.
        /// </summary>
        /// <param name="prob">The probability that a value of true will be returned.</param>
        /// <returns>
        /// True if the value of NextDouble is less than the value given; false if not.
        /// Thus a given probability of 1 will always generate true, and 0 will always generate false.
        /// </returns>
        protected bool NextBool (double prob)
        {
            return (NextDouble() < prob);
        }

        /// <summary>
        /// Gets a value indicating whether fuzzing should be performed.
        /// </summary>
        /// <returns>True if fuzzing should occur; false if not.</returns>
        protected bool FuzzCheck ()
        {
            return (Fuzz && NextBool(Probability));
        }

        /// <summary>
        /// Determines the size of the object by serializing it.
        /// </summary>
        /// <param name="obj">The object to size.</param>
        /// <returns>The length of the byte stream after serializing.</returns>
        protected long InefficientSizeOf (object obj)
        {
            MemoryStream stream = new MemoryStream();
            BinaryWriter membw = new BinaryWriter(stream);

            StandardSerializer(membw, obj);

            return stream.Length;
        }

        /// <summary>
        /// Writes random bytes to the given writer based on the size of the given object.
        /// The size is determined by serializing the object, so if you determine it faster, use that size.
        /// </summary>
        /// <param name="bw">The writer to write with.</param>
        /// <param name="obj">The object to write.</param>
        protected void InefficientRandomBytesWriter (BinaryWriter bw, object obj)
        {
            byte[] bytes = new byte[InefficientSizeOf(obj)];
            NextBytes(bytes);
            bw.Write(bytes);
        }

        public FieldInfo GetFieldInfoByName (string Name )
        {
            FieldInfo[] fields = this.Fields;

            foreach (FieldInfo field in fields)
            {
                if (field.Name == Name)
                    return field;
            }
            return null;
        }

        #endregion
    }

    /// <summary>
    /// Extends the <c>FuzzDataAttribute</c> class to give more specific options for arrays and strings.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public class FuzzArrayAttribute : FuzzDataAttribute
    {
        #region Attribute Fields

        /// <summary>
        /// The chance that the null terminator status will be changed.
        /// </summary>
        public double NullTermProbability = 1.0;

        /// <summary>
        /// The chance that the number of elements written will be changed.
        /// </summary>
        public double LengthProbability = 1.0;

        /// <summary>
        /// The probability that an individual element will be fuzzed when written.
        /// </summary>
        public double ElementProbability = 1.0;

        #endregion

        #region Properties

        /// <summary>
        /// The fuzzer for individual elements of the array.
        /// </summary>
        protected FuzzDataAttribute ElementFuzz = null;

        #endregion

        /// <summary>
        /// Writes an array or string to the given destination.
        /// </summary>
        /// <param name="bw">The destination to write to.</param>
        /// <param name="obj">The object to write.</param>
        /// <param name="fi">The FieldInfo for the field that the object came from.</param>
        /// <param name="encoding">The encoding for string-like objects.</param>
        /// <param name="isNullTerm">If true and this is a string-like object, it will be null-terminated.</param>
        /// <param name="totalSize">If positive, the minimum number of elements to write.</param>
        /// <returns>
        /// True if the object was fuzzed when writing; false if not.
        /// </returns>
        /// <remarks>
        /// The base of this class is used to determine whether the entire array is fuzzed.  For individual element
        /// fuzzing probability, see ElementProbability.
        /// </remarks>
        public bool FuzzWriteArray (BinaryWriter bw, object obj, FieldInfo fi, Encoding encoding, 
            bool isNullTerm, int totalSize)
        {
            // check to see if we should be fuzzing
            if (FuzzCheck())
            {
                // sync with subclass
                ElementFuzz.Fuzz = true;
                ElementFuzz.Probability = ElementProbability;

                isNullTerm = (isNullTerm != NextBool(NullTermProbability));
                if (NextBool(LengthProbability))
                {
                    // for now we will change the length to between 0 and twice its size
                    totalSize = (int) (2 * totalSize * NextDouble() + 0.5);
                }
            }
            else
            {
                // sync with subclass
                ElementFuzz.Fuzz = false;
            }

            bool isUnicode = (encoding is UnicodeEncoding);
            int elementCount = 0;

            Array objArray = obj as Array;
            string objString = obj as string;

            if (obj != null)
            {
                if (fi.FieldType.IsArray)
                {
                    elementCount = objArray.Length;
                    elementCount = Math.Min(elementCount, totalSize);

                    // its just a string...
                    if (fi.FieldType.GetElementType() == typeof(char))
                    {
                        char[] objCharArray = (char[]) objArray;
                        byte[] bytes = new byte[(isUnicode ? 2 : 1)];

                        for (int j = 0; j < elementCount; ++j)
                        {
                            encoding.GetBytes(objCharArray, j, 1, bytes, 0);
                            ElementFuzz.FuzzWrite(bw, bytes);
                        }

                        if (isNullTerm)
                        {
                            ++elementCount;
                            encoding.GetBytes(new char[] { '\0' }, 0, 1, bytes, 0);
                            // direct write as we have already fuzzed the null terminator
                            bw.Write(bytes);
                        }
                    }
                    else
                    {
                        for (int j = 0; j < elementCount; ++j)
                        {
                            ElementFuzz.FuzzWrite(bw, objArray.GetValue(j));
                        }
                    }
                }
                // not an array, so it better be a string
                else
                {
                    elementCount = objString.Length;
                    elementCount = Math.Min(elementCount, totalSize);

                    byte[] bytes = new byte[(isUnicode ? 2 : 1)];

                    for (int j = 0; j < elementCount; ++j)
                    {
                        encoding.GetBytes(objString, j, 1, bytes, 0);
                        ElementFuzz.FuzzWrite(bw, bytes);
                    }

                    if (isNullTerm)
                    {
                        objString += '\0';
                        ++elementCount;
                        encoding.GetBytes(new char[] { '\0' }, 0, 1, bytes, 0);
                        // direct write as we have already fuzzed the null terminator
                        bw.Write(bytes);
                    }
                }
            }

            // Pad the end of the array/string with 0's if nescessary
            if (totalSize > 0 && totalSize > elementCount)
            {
                if (fi.FieldType.IsArray)
                {
                    Type elemType = fi.FieldType.GetElementType();

                    ConstructorInfo ci = elemType.GetConstructor(Type.EmptyTypes);
                    int elemSize = 1;

                    if (ci != null)
                    {
                        elemSize = (int) InefficientSizeOf(ci.Invoke(null));
                    }

                    // instead of using the real fuzz class here, we will just do a simple random bytes fuzz
                    // these are just empty slots anyway, so its ok
                    for (int j = elementCount; j < totalSize; ++j)
                    {
                        byte[] arr = new byte[elemSize];

                        if (NextBool(ElementProbability))
                        {
                            NextBytes(arr);
                        }

                        bw.Write(arr);
                    }
                }
                else
                {
                    int remaining_chars = (totalSize - encoding.GetByteCount(objString)) / (isUnicode ? 2 : 1);

                    for (int i = 0; i < remaining_chars; ++i)
                    {
                        byte[] arr = new byte[(isUnicode ? 2 : 1)];

                        if (NextBool(ElementProbability))
                        {
                            NextBytes(arr);
                        }

                        bw.Write(arr);
                    }
                }
            }

            return ElementFuzz.Fuzz;
        }

        /// <summary>
        /// Sets the element fuzzer to a given value.
        /// </summary>
        /// <param name="elem_attr">The element fuzzer to use.</param>
        internal void SetElementFuzz (FuzzDataAttribute elem_attr)
        {
            ElementFuzz = elem_attr;
            ElementFuzz.InheritProperties(this);
            ElementFuzz.Probability = ElementProbability;
        }

        #region Overrides

        /// <summary>
        /// Inherits properties from its parent.
        /// </summary>
        /// <param name="fuzzAttr">The attribute to inherit from.</param>
        public override void InheritProperties (FuzzDataAttribute fuzzAttr)
        {
            base.InheritProperties(fuzzAttr);

            FuzzArrayAttribute faa = fuzzAttr as FuzzArrayAttribute;
            if (faa != null)
            {
                this.NullTermProbability = faa.NullTermProbability;
                this.LengthProbability = faa.LengthProbability;
                this.ElementProbability = faa.ElementProbability;
            }

            if (fuzzAttr.Properties != null)
            {
                if (fuzzAttr.Properties.ContainsKey("NullTermProbability"))
                {
                    this.NullTermProbability = (double) fuzzAttr.Properties["NullTermProbability"];
                }

                if (fuzzAttr.Properties.ContainsKey("LengthProbability"))
                {
                    this.LengthProbability = (double) fuzzAttr.Properties["LengthProbability"];
                }

                if (fuzzAttr.Properties.ContainsKey("ElementProbability"))
                {
                    this.ElementProbability = (double) fuzzAttr.Properties["ElementProbability"];
                }
            }
        }

        #endregion
    }

    /// <summary>
    /// Extends the <c>FuzzDataAttribute</c> class to give more specific options for chars.
    /// </summary>
    public class FuzzCharAttribute : FuzzDataAttribute
    {
        #region Attribute Fields

        /// <summary>
        /// The name of the character encoding to use.
        /// </summary>
        public string CharacterEncoding = "utf-8";

        /// <summary>
        /// Sets the character encoding to the specified type.
        /// </summary>
        /// <param name="encoding">The name of the encoding to use.</param>
        public void SetEncodingByName (string encoding)
        {
            if (CharacterEncoding != encoding)
            {
                CharacterEncoding = encoding;
                CharEnc = Encoding.GetEncoding(CharacterEncoding);
            }
        }

        /// <summary>
        /// Sets the character encoding to the specified type.
        /// </summary>
        /// <param name="encoding">The encoding to use.</param>
        public void SetEncodingByObject (Encoding encoding)
        {
            if (CharEnc != encoding)
            {
                CharEnc = encoding;
                CharacterEncoding = CharEnc.WebName;
            }
        }

        #endregion

        #region Properties

        /// <summary>
        /// The character encoding to use.
        /// </summary>
        protected Encoding CharEnc = Encoding.UTF8;

        #endregion

        #region Constructors

        /// <summary>
        /// Creates a default char fuzzer.
        /// </summary>
        public FuzzCharAttribute ()
        {
            ConstructorCommon();
        }

        /// <summary>
        /// Creates a char fuzzer using the specified encoding.
        /// </summary>
        public FuzzCharAttribute (string enc)
        {
            ConstructorCommon();
            SetEncodingByName(enc);
        }

        /// <summary>
        /// Creates a char fuzzer using the specified encoding.
        /// </summary>
        public FuzzCharAttribute (Encoding enc)
        {
            ConstructorCommon();
            SetEncodingByObject(enc);
        }

        /// <summary>
        /// Every constructor should call this.
        /// </summary>
        private void ConstructorCommon ()
        {
            StandardSerializer = new CustomSerializer(this.StandardWrite);
            RandomByteSerializer = new CustomSerializer(this.RandomByteWrite);
        }

        #endregion

        #region Custom Serializers

        /// <summary>
        /// Intercepts byte arrays and writes them, as the WireData writer does not handle them.
        /// Also properly encodes the char for writing.
        /// </summary>
        /// <param name="bw">The writer to write to.</param>
        /// <param name="obj">The object to write.</param>
        protected void StandardWrite (BinaryWriter bw, object obj)
        {
            // byte[]
            if (typeof(byte[]).IsAssignableFrom(obj.GetType()))
            {
                bw.Write((byte[]) obj);
            }
            // char
            else
            {
                bw.Write(CharEnc.GetBytes(new char[] { (char) obj }));
            }
        }

        /// <summary>
        /// Intercepts byte arrays and writes them, as the WireData writer does not handle them.
        /// </summary>
        /// <param name="bw">The writer to write to.</param>
        /// <param name="obj">The object to write.</param>
        protected void RandomByteWrite (BinaryWriter bw, object obj)
        {
            byte[] rand_bytes = null;

            // byte[]
            if (typeof(byte[]).IsAssignableFrom(obj.GetType()))
            {
                rand_bytes = new byte[((byte[]) obj).Length];
            }
            // char
            else
            {
                rand_bytes = new byte[CharEnc.GetByteCount(new char[] { (char) obj })];
            }

            NextBytes(rand_bytes);
            bw.Write(rand_bytes);
        }

        #endregion

        #region Overrides

        /// <summary>
        /// Returns an array containing the char type.
        /// </summary>
        /// <returns>An array containing the char type.</returns>
        public override Type[] GetFuzzTypes ()
        {
            return new Type[] { typeof(char) };
        }

        #endregion
    }

    /// <summary>
    /// Utility class to allow WireData classes that override WriteStream to fuzz more easily.
    /// </summary>
    public class WireDataFuzzHelper
    {
        /// <summary>
        /// The FieldCache of the given type.
        /// </summary>
        protected ServerTestFramework.WireData.FieldCache _fc = null;

        /// <summary>
        /// Creates a WireDataFuzzHelper with the given type.
        /// </summary>
        /// <param name="type">The type to help with.</param>
        public WireDataFuzzHelper (Type type)
        {
            _fc = WireData.GetFieldCacheLine(type);
        }

        /// <summary>
        /// Checks whether the given type has fuzzing turned on.
        /// If not you can follow the normal code path.
        /// </summary>
        public bool Fuzz
        {
            get
            {
                return (WireData.Fuzz && _fc != null && _fc.FuzzClass);
            }
        }

        /// <summary>
        /// Checks whether the field of the type has fuzzing turned on.
        /// This function assumes that Fuzz returns true, otherwise there would be no reason
        /// to have gotten this far.
        /// </summary>
        /// <param name="fieldName">The name of the field to check for fuzzing.</param>
        /// <returns>True if the field has fuzzing turned on; false if it does not.</returns>
        public bool this[string fieldName]
        {
            get
            {
                uint i = _fc.GetFieldIndex(fieldName);
                return (_fc.FuzzInfo[i] != null && _fc.FuzzInfo[i].Fuzz);
            }
        }

        /// <summary>
        /// Writes the object using the FuzzDataAttribute associated with the field.
        /// This function assumes that [fieldName] returns true.
        /// </summary>
        /// <param name="fieldName">The field to write.</param>
        /// <param name="bw">The writer to write to.</param>
        /// <param name="obj">The object to write.</param>
        public void Write (string fieldName, BinaryWriter bw, object obj)
        {
            uint i = _fc.GetFieldIndex(fieldName);
            _fc.FuzzInfo[i].FuzzWrite(bw, obj);
        }

        /// <summary>
        /// Writes the object using the FuzzDataAttribute associated with the field.
        /// This function first checks that [fieldName] returns true.
        /// </summary>
        /// <param name="fieldName">The field to write.</param>
        /// <param name="bw">The writer to write to.</param>
        /// <param name="obj">The object to write.</param>
        /// <returns>True if [fieldName] is true, which also means that the field was written; false otherwise.</returns>
        public bool CheckWrite (string fieldName, BinaryWriter bw, object obj)
        {
            if (this[fieldName])
            {
                uint i = _fc.GetFieldIndex(fieldName);

                Type obj_type = obj.GetType();

                if (obj_type.IsArray || obj_type == typeof(string))
                {
                    FuzzArrayAttribute faa = _fc.FuzzInfo[i] as FuzzArrayAttribute;

                    if (faa == null)
                    {
                        throw new FuzzDataAttributeException("Attempt to fuzz an array not using a " +
                            "FuzzArrayAttribute.");
                    }

                    // This is not exactly correct for char[] and string, they will need some work
                    // Basically its not using the standard WireData encoders (make them internal, not protected)
                    // and it doesn't use NullTermOverride, which is an instance field of WireData
                    faa.FuzzWriteArray(bw, obj, _fc.Fields[i],
                        (_fc.WireInfo[i].UnicodeEncoded ? Encoding.Unicode : Encoding.UTF8),
                        _fc.WireInfo[i].NullTerminated, 
                        (obj_type.IsArray ? ((Array) obj).Length : ((string) obj).Length ));
                }
                else
                {
                    _fc.FuzzInfo[i].FuzzWrite(bw, obj);
                }

                return true;
            }

            return false;
        }
    }

#if false
    /// <summary>
    /// Contains more specific properties for fuzzing numeric data.
    /// </summary>
    /// <typeparam name="T">A numeric data type, see GetFuzzTypes for a list of possibilities.</typeparam>
    [AttributeUsage(AttributeTargets.Field)]
    public class NumericFuzzData<T> : FuzzDataAttribute
    {
        /// <summary>A static storage for the minimum value of the type.</summary>
        protected static T TypeMin;
        /// <summary>A static storage for the maximum value of the type.</summary>
        protected static T TypeMax;

        /// <summary>
        /// Static constructor to get the min and max values for the type.
        /// </summary>
        static NumericFuzzData ()
        {
            try
            {
                TypeMin = (T) typeof(T).InvokeMember("MinValue", BindingFlags.Public | BindingFlags.Static |
                    BindingFlags.GetField, null, null, new object[] { });
                TypeMin = (T) typeof(T).InvokeMember("MaxValue", BindingFlags.Public | BindingFlags.Static |
                    BindingFlags.GetField, null, null, new object[] { });
            }
            finally
            {
                TypeMin = (T) 0;
                TypeMax = (T) 0;
            }
        }

        /// <summary>The minimum value to generate when fuzzing: the range [Min, Max).</summary>
        public T Min = TypeMin;

        /// <summary>The maximum value to generate when fuzzing: the range [Min, Max).</summary>
        public T Max = TypeMax;

        /// <summary>
        /// Creates a new numeric fuzzing attribute with the default values.
        /// </summary>
        public NumericFuzzData () { }

        /// <summary>
        /// Creates a new numeric fuzzing attribute with the given properties.
        /// </summary>
        /// <param name="objs"></param>
        public NumericFuzzData (params object[] objs) : base(objs) { }

        /// <summary>The types that we can fuzz.</summary>
        private readonly Type[] _fuzzTypes = new Type[] { 
            typeof(SByte), typeof(Byte),                    // 8 bit integers
            typeof(Int16), typeof(UInt16), typeof(Char),    // 16 bit integers
            typeof(Int32), typeof(UInt32),                  // 32 bit integers
            typeof(Int64), typeof(UInt64),                  // 64 bit integers
            typeof(Single), typeof(Double),                 // floating point
            typeof(Decimal)                                 // decimal
        };

        /// <summary>
        /// Gets the numeric types that we can fuzz.
        /// </summary>
        /// <returns>The numeric types that we can fuzz.</returns>
        public override Type[] GetFuzzTypes ()
        {
            return _fuzzTypes;
        }

        /// <summary>
        /// Attempts to get the properties that we  from the d
        /// </summary>
        /// <param name="fuzzAttr">The attribute to inherit from.</param>
        public override void InheritProperties (FuzzDataAttribute fuzzAttr)
        {
            base.InheritProperties(fuzzAttr);

            NumericFuzzData<T> numFuzz = fuzzAttr as NumericFuzzData<T>;
            if (numFuzz != null)
            {
                this.Min = numFuzz.Min;
                this.Max = numFuzz.Max;
            }

            if (fuzzAttr.Properties != null)
            {
                if (fuzzAttr.Properties.ContainsKey("Min"))
                {
                    this.Min = (T) fuzzAttr.Properties["Min"];
                }

                if (fuzzAttr.Properties.ContainsKey("Max"))
                {
                    this.Max = (T) fuzzAttr.Properties["Max"];
                }
            }
        }

        /// <summary>
        /// Writes the object to the writer, possibly fuzzes the written value, but does not change it.
        /// </summary>
        /// <param name="bw">The destination to write to.</param>
        /// <param name="obj">The object to fuzz.</param>
        protected virtual void FuzzWriteInternal (BinaryWriter bw, object obj)
        {
            //T diff = Max - Min;
            //StandardWrite(Min + (T) (diff * NextDouble()));
        }
    }
    
    static class Fuzzer
    {
        /// <summary>
        /// Random number generator used to... umm.. generate random numbers
        /// </summary>
        private static Random rand = new Random();

        /// <summary>
        /// Reseeds the random number generator, this should only really be done when you start out
        /// it's useful if you need to repro an exact refuzz to verify fixes.
        /// </summary>
        /// <param name="seed"></param>
        public static void SeedRandom(int seed)
        {
            rand = new Random(seed);
        }

        /// <summary>
        /// This will take in an object and it's fuzz attributes and then make the correct call for the data type
        /// that the object is.
        /// 
        /// I had to do it this way, because you need to get the attributes from the class, and there was no way
        /// to pull the attribute directly from the object passed in, that I knew of.
        /// </summary>
        /// <param name="o"></param>
        /// <param name="dataAttribute"></param>
        public static object FuzzObject(object o)
        {
            FuzzDataAttribute temp = new FuzzDataAttribute();
            return FuzzObject( o, temp);

        }
        public static object FuzzObject(object o, FuzzDataAttribute dataAttribute)
        {
            // Make sure it's a fuzzable variable before doing any more work.
            if (dataAttribute.doNotFuzz == true)
                return o;

            // Validate that min and max are correct, min < max
            if (dataAttribute.min > dataAttribute.max)
            {
                int temp = (int)dataAttribute.max;
                dataAttribute.max = dataAttribute.min;
                dataAttribute.min = temp;
            }

            Type type = o.GetType();
            if (type == typeof(bool))
            {
                return FuzzBoolean(o, dataAttribute);
            }
            else if (type == typeof(byte))
            {
                return FuzzByte(o, dataAttribute);
            }
            else if (type == typeof(char))
            {
                return FuzzChar(o, dataAttribute);
            }
            else if (type == typeof(decimal))
            {
                return FuzzDecimal(o, dataAttribute);
            }
            else if (type == typeof(double))
            {
                return FuzzDouble(o, dataAttribute);
            }
            else if (type == typeof(float))
            {
                return FuzzFloat(o, dataAttribute);
            }
            else if (type == typeof(short))
            {
                return FuzzShort(o, dataAttribute);
            }
            else if (type == typeof(int))
            {
                return FuzzInt(o, dataAttribute);
            }
            else if (type == typeof(long))
            {
                return FuzzLong(o, dataAttribute);
            }
            else if (type == typeof(sbyte))
            {
                return FuzzSByte(o, dataAttribute);
            }
            else if (type == typeof(ushort))
            {
                return FuzzUShort(o, dataAttribute);
            }
            else if (type == typeof(uint))
            {
                return FuzzUInt(o, dataAttribute);
            }
            else if (type == typeof(ulong))
            {
                return FuzzULong(o, dataAttribute);
            }
            return o;
        }

        //*************************************
        // Fuzz methods based on data type.
        //*************************************
        public static object FuzzBoolean(object data, FuzzDataAttribute dataAttrib)
        {
            int temp = rand.Next(0, 2);
            if (temp == 0)
                data = false;
            else
                data = true;
            return data;
        }

        public static object FuzzByte(object data, FuzzDataAttribute dataAttrib)
        {
            if (dataAttrib.min == dataAttrib.max)
            {
                data = (byte)rand.Next(byte.MaxValue + 1);
            }
            else
            {
                data = (byte)rand.Next((int)dataAttrib.min, (int)dataAttrib.max % (byte.MaxValue + 1));
            }
            return data;
        }

        public static object FuzzChar(object data, FuzzDataAttribute dataAttrib)
        {
            //data = (char)rand.Next(char.MaxValue);
            if (dataAttrib.min == dataAttrib.max)
            {
                // Limit to ascii for now.
                data = (char)rand.Next(128);
            }
            else
            {
                data = (char)rand.Next((int)dataAttrib.min, (int)dataAttrib.max);
            }
            return data;
        }

        public static object FuzzDecimal(object data, FuzzDataAttribute dataAttrib)
        {
            int[] hiMidLo = new int[3];
            byte powerOfTen = 0;
            decimal tempDecimal = 0;
            // Create the high middle and low part of the decimal number
            for (int i = 0; i < 3; i++)
            {
                hiMidLo[i] = rand.Next(int.MinValue, int.MaxValue);
            }

            // Randomize the power value
            if (dataAttrib.min == dataAttrib.max)
            {
                // Get a random power of ten within the acceptable range
                powerOfTen = (byte)rand.Next(0, 28 + 1);
            }
            else
            {
                powerOfTen = (byte)rand.Next((int)dataAttrib.min % (28 + 1), (int)dataAttrib.max % (28 + 1));
            }

            // Randomize if it is positive or negative
            if (dataAttrib.positiveOnly == dataAttrib.negativeOnly)
            {
                bool randPosNeg = Convert.ToBoolean(rand.Next(0, 2));
                tempDecimal = new decimal(hiMidLo[0], hiMidLo[1], hiMidLo[2], randPosNeg, powerOfTen);
            }
            else if (dataAttrib.positiveOnly == true)
            {
                tempDecimal = new decimal(hiMidLo[0], hiMidLo[1], hiMidLo[2], false, powerOfTen);
            }
            else if (dataAttrib.negativeOnly == true)
            {
                tempDecimal = new decimal(hiMidLo[0], hiMidLo[1], hiMidLo[2], true, powerOfTen);
            }

            data = tempDecimal;
            return data;
        }

        public static object FuzzDouble(object data, FuzzDataAttribute dataAttrib)
        {
            if (dataAttrib.min == dataAttrib.max)
            {
                data = rand.NextDouble() * double.MaxValue;
            }
            else
            {
                double maxMinusMin = dataAttrib.max - dataAttrib.min;
                data = rand.NextDouble() * Math.Abs(maxMinusMin) + dataAttrib.min;
            }
            return data;
        }

        public static object FuzzShort(object data, FuzzDataAttribute dataAttrib)
        {
            if (dataAttrib.min == dataAttrib.max)
            {
                data = (short)rand.Next(short.MinValue, short.MaxValue + 1);
            }
            else
            {
                data = (short)rand.Next((int)dataAttrib.min, (int)dataAttrib.max + 1);
            }
            return data;
        }

        public static object FuzzInt(object data, FuzzDataAttribute dataAttrib)
        {
            // If a min and max have been set, then use them.
            if (dataAttrib.min == dataAttrib.max)
            {
                data = rand.Next(int.MinValue, int.MaxValue);
            }
            else
            {
                data = rand.Next((int)dataAttrib.min, (int)dataAttrib.max + 1);
            }
            return data;
        }

        public static object FuzzLong(object data, FuzzDataAttribute dataAttrib)
        {
            if (dataAttrib.min == dataAttrib.max)
            {
                data = (long)(rand.NextDouble() * long.MaxValue * 2 - long.MaxValue);
            }
            else
            {
                long maxMinusMin = (long)(dataAttrib.max - dataAttrib.min);
                data = (long)(rand.NextDouble() * Math.Abs(maxMinusMin) + dataAttrib.min);
            }
            return data;
        }

        public static object FuzzSByte(object data, FuzzDataAttribute dataAttrib)
        {
            if (dataAttrib.min == dataAttrib.max)
            {
                data = (sbyte)rand.Next(sbyte.MinValue, sbyte.MaxValue + 1);
            }
            else
            {
                data = (sbyte)rand.Next((int)dataAttrib.min, (int)dataAttrib.max + 1);
            }
            return data;
        }

        public static object FuzzFloat(object data, FuzzDataAttribute dataAttrib)
        {
            if (dataAttrib.min == dataAttrib.max)
            {
                data = (float)(rand.NextDouble() * float.MaxValue);
            }
            else
            {
                float maxMinusMin = (float)dataAttrib.max - (float)dataAttrib.min;
                data = (rand.NextDouble() * Math.Abs(maxMinusMin) + (float)dataAttrib.min);
            }
            return data;
        }

        public static object FuzzUShort(object data, FuzzDataAttribute dataAttrib)
        {
            if (dataAttrib.min == dataAttrib.max)
            {
                data = (ushort)rand.Next(ushort.MinValue, ushort.MaxValue + 1);
            }
            else
            {
                data = (ushort)rand.Next((int)dataAttrib.min, (int)dataAttrib.max + 1);
            }
            return data;
        }

        public static object FuzzUInt(object data, FuzzDataAttribute dataAttrib)
        {
            if (dataAttrib.min == dataAttrib.max)
            {
                data = (uint)(rand.NextDouble() * uint.MaxValue);
            }
            else
            {
                data = (uint)rand.Next((int)dataAttrib.min, (int)dataAttrib.max + 1);
            }
            return data;
        }

        public static object FuzzULong(object data, FuzzDataAttribute dataAttrib)
        {
            if (dataAttrib.min == dataAttrib.max)
            {
                data = (ulong)(rand.NextDouble() * ulong.MaxValue);
            }
            else
            {
                data = (ulong)rand.Next((int)dataAttrib.min, (int)dataAttrib.max + 1);
            }
            return data;
        }
    }
#endif

}
