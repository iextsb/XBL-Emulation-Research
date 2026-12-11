using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace STF.common.utilities2
{
    /// <summary>
    /// Facade for key lookup against a IMultiKeyCollection.
    /// </summary>
    /// <typeparam name="TDescId">Type associated with unique descriptor identifier.</typeparam>
    /// <typeparam name="TKey">Type associated with key for the specified descriptor id.</typeparam>
    /// <typeparam name="TValue">Value type associated with the collection.</typeparam>
    public class MultiKeyLookup<TDescId, TKey, TValue> : IEnumerable<TKey>
    {
        IMultiKeyCollection<TDescId, TValue> owner;
        TDescId descId;

        /// <summary>
        /// Initializes a new instance of the MultiKeyLookup class.
        /// </summary>
        /// <param name="owner">Owner MultiKeyCollection.</param>
        /// <param name="descId">Descriptor id associated with the keys handled by this class.</param>
        public MultiKeyLookup(IMultiKeyCollection<TDescId, TValue> owner, TDescId descId)
        {
            if (null == owner)
            {
                throw new ArgumentNullException("owner");
            }

            if (null == descId)
            {
                throw new ArgumentNullException("descId");
            }

            this.owner = owner;
            this.descId = descId;
        }

        /// <summary>
        /// Gets the value associated with the specified key.
        /// </summary>
        /// <param name="key">Key to lookup.</param>
        /// <returns>Returns the value associated with the specified oridinal.</returns>
        public TValue this[TKey key]
        {
            get
            {
                return owner[descId, key];
            }
        }

        /// <summary>
        /// Determines whether the specified key is present under the specified key descriptor.
        /// </summary>
        /// <param name="id">Identifier associated with the target key descriptor.</param>
        /// <param name="key">Key associated with the target key descripotor to query against.</param>
        /// <returns>Return true if the key is present under the specified descriptor; otherwise, false.</returns>
        public bool ContainsKey(TKey key)
        {
            return owner.ContainsKey(descId, key);
        }

        /// <summary>
        /// Gets a value from the collection with the specified key.
        /// </summary>
        /// <param name="id">Identifer associated with the target key descriptor.</param>
        /// <param name="key">Key of the value under the specified key descriptor.</param>
        /// <param name="value">
        /// When this method returns, contains the value associated with the specified 
        /// key/descriptor pair, if both are found; otherwise, the default value for 
        /// the associated type.
        /// </param>
        /// <returns>Returns true when the value is found; otherwise, false.</returns>
        public bool TryGetValue(TKey key, out TValue value)
        {
            return owner.TryGetValue(descId, key, out value);
        }

        /// <summary>
        /// Returns an enumerator that iterates through a collection.
        /// </summary>
        /// <returns>An IEnumerator(TKey) object that can be used to iterate through the collection.</returns>
        public IEnumerator<TKey> GetEnumerator()
        {
            return owner.GetKeys<TKey>(descId).GetEnumerator();
        }

        /// <summary>
        /// Returns an enumerator that iterates through a collection
        /// </summary>
        /// <returns>An IEnumerator object that can be used to iterate through the collection.</returns>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return owner.GetKeys<TKey>(descId).GetEnumerator();
        }
    }
}
