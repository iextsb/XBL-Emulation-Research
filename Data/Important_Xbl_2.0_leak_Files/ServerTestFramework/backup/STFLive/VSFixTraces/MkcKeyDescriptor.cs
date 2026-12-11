using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace STF.common.utilities2
{
    /// <summary>
    /// Describes essential details for MultiKeyCollection key's
    /// </summary>
    /// <typeparam name="TDescId">Type associated with unique descriptor identifier.</typeparam>
    /// <typeparam name="TValue">Value type associated with the collection.</typeparam>
    public interface IKeyDescriptor<TDescId, TValue>
    {
        /// <summary>
        /// Gets the type associated with the key.
        /// </summary>
        Type KeyType
        {
            get;
        }

        /// <summary>
        /// Gets a delegate responsible for extracting the key from the value.
        /// </summary>
        Func<TValue, object> KeyExtractor
        {
            get;
        }

        /// <summary>
        /// Gets the identifier associated with this descriptor.  This identifier must be 
        /// unique within the scope of a MultiKeyCollection.
        /// </summary>
        TDescId Identifier
        {
            get;
        }
    }

    /// <summary>
    /// Describes essential details for MultiKeyCollection key's.  The key type
    /// is strongly typed in this interface.
    /// </summary>
    /// <typeparam name="TDescId">Type associated with unique descriptor identifier.</typeparam>
    /// <typeparam name="TKey">Type associated with the key.</typeparam>
    /// <typeparam name="TValue">Value type associated with the collection.</typeparam>
    public interface IKeyDescriptor<TDescId, TKey, TValue> : IKeyDescriptor<TDescId, TValue>
    {
        /// <summary>
        /// Gets a delegate responsible for extracting the strongly typed key from the value.
        /// </summary>
        Func<TValue, TKey> TypedKeyExtractor
        {
            get;
        }
    }

    /// <summary>
    /// This class describes MultiKeyCollection key details in a strongly typed fashion.
    /// </summary>
    /// <typeparam name="TDescId">Type associated with unique descriptor identifier.</typeparam>
    /// <typeparam name="TKey">Type associated with the key.</typeparam>
    /// <typeparam name="TValue">Value type associated with the collection.</typeparam>
    public sealed class KeyDescriptor<TDescId, TKey, TValue> : IKeyDescriptor<TDescId, TKey, TValue>
    {
        private TDescId identifier;
        private Func<TValue, TKey> typed_extractor;
        private Func<TValue, object> untyped_extractor;

        /// <summary>
        /// Initializes a new instance of the KeyDescriptor.
        /// </summary>
        /// <param name="identifier">Identifier associated with the descriptor.</param>
        /// <param name="extractor">Delegate used to extract the key from the value.</param>
        public KeyDescriptor(TDescId identifier, Func<TValue, TKey> extractor)
        {
            if (null == extractor)
            {
                throw new ArgumentNullException("extractor");
            }

            if (null == identifier)
            {
                throw new ArgumentNullException("identifier");
            }

            this.identifier = identifier;
            this.typed_extractor = extractor;
            this.untyped_extractor = o => typed_extractor(o);
        }

        /// <summary>
        /// Gets a delegate responsible for extracting the strongly typed key from the value.
        /// </summary>
        public Func<TValue, TKey> TypedKeyExtractor
        {
            get { return typed_extractor; }
        }

        /// <summary>
        /// Gets the type associated with the key.
        /// </summary>
        public Type KeyType
        {
            get { return typeof(TKey); }
        }

        /// <summary>
        /// Gets a delegate responsible for extracting the key from the value.
        /// </summary>
        Func<TValue, object> IKeyDescriptor<TDescId, TValue>.KeyExtractor
        {
            get { return untyped_extractor; }
        }

        /// <summary>
        /// Gets the identifier associated with this descriptor.  This identifier must be 
        /// unique within the scope of a MultiKeyCollection.
        /// </summary>
        public TDescId Identifier
        {
            get { return identifier; }
        }

        /// <summary>
        /// Converts the object to a string represention.
        /// </summary>
        /// <returns>Returns the string representation of the object.</returns>
        public override string ToString()
        {
            if (null == Identifier)
            {
                return "(null)";
            }

            return Identifier.ToString();
        }
    }
}
