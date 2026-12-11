using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace STF.common.utilities2
{
    /// <summary>
    /// Represents a collection of multiple key/value tuples.
    /// </summary>
    /// <typeparam name="TKeyId">Type associated with key identifier.</typeparam>
    /// <typeparam name="TValue">Type associated with values in the collection.</typeparam>
    public interface IMultiKeyCollection<TDescId, TValue> : ICollection<TValue>
    {
        /***** Descriptor Access *****/

        /// <summary>
        /// Get the IKeyDescriptor associated with the specified key identifier.
        /// </summary>
        /// <param name="id">Identifier associated with a descriptor.</param>
        /// <returns>Returns the IKeyDescriptor associated with the specified identifier.</returns>
        IKeyDescriptor<TDescId, TValue> this[TDescId id] { get; }

        /// <summary>
        /// Gets an enumerator of the key descriptors registered with this collection.
        /// </summary>
        IEnumerable<IKeyDescriptor<TDescId, TValue>> Descriptors { get; }

        /// <summary>
        /// Indicates whether a descriptor is mapped to the specified identifier.
        /// </summary>
        /// <param name="id">Descriptor identifier to perform the query against.</param>
        /// <returns>Returns true if a key descriptor is registered to the specified identifier; otherwise false.</returns>
        bool ContainsDescriptor(TDescId id);

        /// <summary>
        /// Gets the descriptor associated with the specified descriptor identifier.
        /// </summary>
        /// <param name="id">Identifier associated with the key descriptor.</param>
        /// <param name="descriptor">
        /// When this method returns, contains the descriptor associated with the identifier if found; 
        /// otherwise, the default value for the associated type.
        /// </param>
        /// <returns>Returns true if the descriptor is found; otherwise, false.</returns>
        bool TryGetDescriptor(TDescId id, out IKeyDescriptor<TDescId, TValue> descriptor);

        /// <summary>
        /// Gets the strongly typed descriptor associated with the specified descriptor identifier.
        /// </summary>
        /// <param name="id">Identifier associated with the key descriptor.</param>
        /// <param name="descriptor">
        /// When this method returns, contains the descriptor associated with the identifier if found; 
        /// otherwise, the default value for the associated type.
        /// </param>
        /// <returns>Returns true if the descriptor is found; otherwise, false.</returns>
        bool TryGetDescriptor<TKey>(TDescId id, out IKeyDescriptor<TDescId, TKey, TValue> descriptor);

        /// <summary>
        /// Rebuilds a key lookup table for the specified descriptor.
        /// </summary>
        /// <param name="id">Identifier associated with the key descriptor.</param>
        void RebuildKey(TDescId id);

        /// <summary>
        /// Rebuilds the keys associated with the specified value.
        /// </summary>
        /// <param name="value">Value whose key set will be rebuilt for.</param>
        void RebuildValueKeys(TValue value);

        /***** Value Access *****/

        /// <summary>
        /// Gets the value associated with the specified key descriptor key.
        /// </summary>
        /// <param name="id">Identifier for the descriptor.</param>
        /// <param name="key">The key of the value to get.</param>
        /// <returns>Returns the value associated with the key descriptor key.</returns>
        TValue this[TDescId id, object key] { get; }

        /// <summary>
        /// Gets an enumerator for the values in this collection.
        /// </summary>
        IEnumerable<TValue> Values { get; }

        /// <summary>
        /// Gets an enumerator for the keys in the specified key descriptor.
        /// </summary>
        /// <typeparam name="TKey">Type associated with the keys being returned.</typeparam>
        /// <param name="id">Identifier for the target key descriptor.</param>
        /// <returns>Returns an enumerator for the keys of the specified descriptor.</returns>
        IEnumerable<TKey> GetKeys<TKey>(TDescId id);

        /// <summary>
        /// Determines whether the specified key is present under the specified key descriptor.
        /// </summary>
        /// <param name="id">Identifier associated with the target key descriptor.</param>
        /// <param name="key">Key associated with the target key descripotor to query against.</param>
        /// <returns>Return true if the key is present under the specified descriptor; otherwise, false.</returns>
        bool ContainsKey(TDescId id, object key);

        /// <summary>
        /// Adds multiple values to the collection.
        /// </summary>
        /// <param name="values">Enumeration of values to add.</param>
        void AddRange(IEnumerable<TValue> values);

        /// <summary>
        /// Removes an element from the collection via its key.
        /// </summary>
        /// <param name="id">Identifier associated with the key descriptor.</param>
        /// <param name="key">Key associated with the value.</param>
        /// <returns>Return true if an item was removed; otherwise, false.</returns>
        bool Remove(TDescId id, object key);
        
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
        bool TryGetValue(TDescId id, object key, out TValue value);
    }

    /// <summary>
    /// Represents a coupled-key associative collection of values.  In this construct multiple
    /// key mappings may be mapped to the values in this collection.
    /// </summary>
    /// <typeparam name="TDescId">Type associated with the key descriptor.</typeparam>
    /// <typeparam name="TValue">Type associated with the value.</typeparam>
    public class MultiKeyCollection<TDescId, TValue> : IMultiKeyCollection<TDescId, TValue>
    {
        private Dictionary<TDescId, DescriptorContext> descriptors;
        private LinkedList<TValue> values;
        private ReaderWriterLockSlim sync;
        private MultiKeyCollectionOptions<TDescId> options;

        #region Construction Helpers

        /// <summary>
        /// Initializes the descriptors.
        /// </summary>
        /// <param name="descriptors">Key descriptors to associate with the collection.</param>
        /// <param name="options">Key collection options.</param>
        private void InitializeDescriptors(IEnumerable<IKeyDescriptor<TDescId, TValue>> descriptors, MultiKeyCollectionOptions<TDescId> options)
        {
            this.options = options;
            this.options.NullOmittingDescriptors = null; // no need to persist this array

            if (null != descriptors)
            {
                TDescId[] nod; // null omitting descriptors

                nod = options.NullOmittingDescriptors ?? new TDescId[0];

                foreach (var descriptor in descriptors)
                {
                    DescriptorContext dc;
   
                    if (this.descriptors.ContainsKey(descriptor.Identifier))
                    {
                        throw new ArgumentException(
                            "Duplicate descriptor key for descriptor identifier: " + ((descriptor.Identifier == null) ? "(null)" : descriptor.Identifier.ToString()),
                            "descriptor");
                    }

                    dc = new DescriptorContext(descriptor);
                    dc.OmitNullKeys = nod.Contains(descriptor.Identifier);

                    this.descriptors.Add(descriptor.Identifier, dc);
                }
            }
        }

        #endregion

        /// <summary>
        /// Initializes a new instance of the MultiKeyCollection.
        /// </summary>
        private MultiKeyCollection()
        {
            this.descriptors = new Dictionary<TDescId, DescriptorContext>();
            this.sync = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);
            this.values = new LinkedList<TValue>();
        }

        /// <summary>
        /// Initializes a new instance of the MultiKeyCollection.
        /// </summary>
        /// <param name="descriptors">Key descriptors to associate with the collection.</param>
        public MultiKeyCollection(params IKeyDescriptor<TDescId, TValue>[] descriptors) : this()
        {
            InitializeDescriptors(descriptors, new MultiKeyCollectionOptions<TDescId>());
        }

        /// <summary>
        /// Initializes a new instance of the MultiKeyCollection.
        /// </summary>
        /// <param name="descriptors">Key descriptors to associate with the collection.</param>
        public MultiKeyCollection(IEnumerable<IKeyDescriptor<TDescId, TValue>> descriptors) : this()
        {
            InitializeDescriptors(descriptors, new MultiKeyCollectionOptions<TDescId>());
        }

        /// <summary>
        /// Initializes a new instance of the MultiKeyCollection.
        /// </summary>
        /// <param name="options">Key collection options.</param>
        /// <param name="descriptors">Key descriptors to associate with the collection.</param>
        public MultiKeyCollection(MultiKeyCollectionOptions<TDescId> options, IEnumerable<IKeyDescriptor<TDescId, TValue>> descriptors) : this()
        {
            InitializeDescriptors(descriptors, options);
        }

        /// <summary>
        /// Initializes a new instance of the MultiKeyCollection.
        /// </summary>
        /// <param name="options">Key collection options.</param>
        /// <param name="descriptors">Key descriptors to associate with the collection.</param>
        public MultiKeyCollection(MultiKeyCollectionOptions<TDescId> options, params IKeyDescriptor<TDescId, TValue>[] descriptors)
            : this()
        {
            InitializeDescriptors(descriptors, options);
        }

        /// <summary>
        /// Get the IKeyDescriptor associated with the specified key identifier.
        /// </summary>
        /// <param name="id">Identifier associated with a descriptor.</param>
        /// <returns>Returns the IKeyDescriptor associated with the specified identifier.</returns>
        public IKeyDescriptor<TDescId, TValue> this[TDescId id]
        {
            get 
            {
                Sync.EnterReadLock();

                try
                {
                    return descriptors[id].Descriptor;
                }
                finally
                {
                    Sync.ExitReadLock();
                }
            }
        }

        /// <summary>
        /// Gets the ReaderWriterLockSlim used internally for synchronization to allow
        /// for external consumer synchronization.
        /// </summary>
        public ReaderWriterLockSlim Sync
        {
            get
            {
                return sync;
            }
        }

        /// <summary>
        /// Gets an enumerator of the key descriptors registered with this collection.
        /// </summary>
        public IEnumerable<IKeyDescriptor<TDescId, TValue>> Descriptors
        {
            get 
            {
                Sync.EnterReadLock();

                try
                {
                    return descriptors.Values.Select(dc => dc.Descriptor);
                }
                finally
                {
                    Sync.ExitReadLock();
                }
            }
        }

        /// <summary>
        /// Indicates whether a descriptor is mapped to the specified identifier.
        /// </summary>
        /// <param name="id">Descriptor identifier to perform the query against.</param>
        /// <returns>Returns true if a key descriptor is registered to the specified identifier; otherwise false.</returns>
        public bool ContainsDescriptor(TDescId id)
        {
            Sync.EnterReadLock();

            try
            {
                return descriptors.ContainsKey(id);
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        /// <summary>
        /// Gets the descriptor associated with the specified descriptor identifier.
        /// </summary>
        /// <param name="id">Identifier associated with the key descriptor.</param>
        /// <param name="descriptor">
        /// When this method returns, contains the descriptor associated with the identifier if found; 
        /// otherwise, the default value for the associated type.
        /// </param>
        /// <returns>Returns true if the descriptor is found; otherwise, false.</returns>
        public bool TryGetDescriptor(TDescId id, out IKeyDescriptor<TDescId, TValue> descriptor)
        {
            Sync.EnterReadLock();

            try
            {
                DescriptorContext desc;

                if (descriptors.TryGetValue(id, out desc))
                {
                    descriptor = desc.Descriptor;
                    return true;
                }

                descriptor = null;

                return false;
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        /// <summary>
        /// Gets the strongly typed descriptor associated with the specified descriptor identifier.
        /// </summary>
        /// <param name="id">Identifier associated with the key descriptor.</param>
        /// <param name="descriptor">
        /// When this method returns, contains the descriptor associated with the identifier if found; 
        /// otherwise, the default value for the associated type.
        /// </param>
        /// <returns>Returns true if the descriptor is found; otherwise, false.</returns>
        public bool TryGetDescriptor<TKey>(TDescId id, out IKeyDescriptor<TDescId, TKey, TValue> descriptor)
        {
            Sync.EnterReadLock();

            try
            {
                DescriptorContext desc;

                if (descriptors.TryGetValue(id, out desc))
                {
                    if (desc.Descriptor is IKeyDescriptor<TDescId, TKey, TValue>)
                    {
                        descriptor = (IKeyDescriptor<TDescId, TKey, TValue>)desc.Descriptor;
                        return true;
                    }
                }

                descriptor = null;

                return false;
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        /// <summary>
        /// Rebuilds a key lookup table for the specified descriptor.
        /// </summary>
        /// <param name="id">Identifier associated with the key descriptor.</param>
        /// <remarks>
        /// This construct is ideal for structures with read-only keys, but
        /// when they are not, this method should be invoked to rebuild the
        /// key table.  In the event that a duplicate is found an exception
        /// will be throw, the collection will be left in the same state it
        /// was in prior to invoking this method.
        /// </remarks>
        public void RebuildKey(TDescId id)
        {
            Sync.EnterWriteLock();

            try
            {
                DescriptorContext oldDesc;

                if (descriptors.TryGetValue(id, out oldDesc))
                {
                    DescriptorContext newDesc;
                    var value = values.First;

                    newDesc = new DescriptorContext(oldDesc.Descriptor);
                    newDesc.OmitNullKeys = oldDesc.OmitNullKeys;

                    while (value != null)
                    {
                        object key;

                        key = oldDesc.Descriptor.KeyExtractor(value.Value);

                        // add null keys only if permitted
                        if (null != key)
                        {
                            if (newDesc.Values.ContainsKey(key))
                            {
                                throw new ArgumentException(
                                    string.Format("Duplicate key found for descriptor identifier: {0}, key: {1}", ((id == null) ? "(null)" : id.ToString()), key), 
                                    "id");
                            }

                            newDesc.Values.Add(key, value);
                        }
                        else if (newDesc.OmitNullKeys == false)
                        {
                            throw new ArgumentException("Null key for descriptor identifier: " + ((id == null) ? "(null)" : id.ToString()), "id");
                        }

                        value = value.Next;
                    }

                    descriptors[id] = newDesc;

                    oldDesc.Values.Clear();
                }
                else
                {
                    throw new ArgumentException(
                        "Descriptor not found with identifier: " + ((id == null) ? "(null)" : id.ToString()),
                        "id");
                }
            }
            finally
            {
                Sync.ExitWriteLock();
            }
        }

        /// <summary>
        /// Rebuilds the keys associated with the specified value.
        /// </summary>
        /// <param name="value">Value whose key set will be rebuilt for.</param>
        /// <remarks>
        /// This construct is ideal for structures with read-only keys, but
        /// when they are not, this method should be invoked to rebuild the
        /// key table.  Encountering an exception here may leave the collection 
        /// in a bad state.
        /// </remarks>
        public void RebuildValueKeys(TValue value)
        {
            LinkedListNode<TValue> target;

            Sync.EnterUpgradeableReadLock();

            try
            {
                // locate the correct linked list node
                target = values.Find(value);
                
                if (null == target)
                {
                    throw new ArgumentException("The specified value is not a member of the collection.", "value");
                }

                Sync.EnterWriteLock();

                try
                {
                    // remove mapping via value (instead of key)
                    foreach (var desc in descriptors.Values)
                    {
                        var pair = desc.Values.FirstOrDefault(p => p.Value == target);

                        // item may not be present if key is null
                        if (null != pair.Value)
                        {
                            desc.Values.Remove(pair.Key);
                        }
                    }

                    // remove the value for the linked list
                    values.Remove(target);
                }
                finally
                {
                    Sync.ExitWriteLock();
                }

                // add the item to the collection
                Add(value);
            }
            finally
            {
                Sync.ExitUpgradeableReadLock();
            }
        }

        /// <summary>
        /// Gets the value associated with the specified key descriptor key.
        /// </summary>
        /// <param name="id">Identifier for the descriptor.</param>
        /// <param name="key">The key of the value to get.</param>
        /// <returns>Returns the value associated with the key descriptor key.</returns>
        public TValue this[TDescId id, object key]
        {
            get
            {
                Sync.EnterReadLock();

                try
                {
                    return descriptors[id].Values[key].Value;
                }
                finally
                {
                    Sync.ExitReadLock();
                }
            }
        }

        /// <summary>
        /// Gets an enumerator for the values in this collection.
        /// </summary>
        public IEnumerable<TValue> Values
        {
            get
            {
                Sync.EnterReadLock();

                try
                {
                    return values.AsEnumerable();
                }
                finally
                {
                    Sync.ExitReadLock();
                }
            }
        }

        /// <summary>
        /// Gets an enumerator for the keys in the specified key descriptor.
        /// </summary>
        /// <typeparam name="TKey">Type associated with the keys being returned.</typeparam>
        /// <param name="id">Identifier for the target key descriptor.</param>
        /// <returns>Returns an enumerator for the keys of the specified descriptor.</returns>
        public IEnumerable<TKey> GetKeys<TKey>(TDescId id)
        {
            Sync.EnterReadLock();

            try
            {
                return descriptors[id].Values.Keys.Cast<TKey>();
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        /// <summary>
        /// Determines whether the specified key is present under the specified key descriptor.
        /// </summary>
        /// <param name="id">Identifier associated with the target key descriptor.</param>
        /// <param name="key">Key associated with the target key descripotor to query against.</param>
        /// <returns>Return true if the key is present under the specified descriptor; otherwise, false.</returns>
        public bool ContainsKey(TDescId id, object key)
        {
            Sync.EnterReadLock();

            try
            {
                DescriptorContext dc;

                if (descriptors.TryGetValue(id, out dc))
                {
                    return dc.Values.ContainsKey(key);
                }

                return false;
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        /// <summary>
        /// Removes an element from the collection via its key.
        /// </summary>
        /// <param name="id">Identifier associated with the key descriptor.</param>
        /// <param name="key">Key associated with the value.</param>
        /// <returns>Return true if an item was removed; otherwise, false.</returns>
        public bool Remove(TDescId id, object key)
        {
            Sync.EnterUpgradeableReadLock();

            try
            {
                DescriptorContext dc;

                if (descriptors.TryGetValue(id, out dc))
                {
                    LinkedListNode<TValue> node;

                    if (dc.Values.TryGetValue(key, out node))
                    {
                        Remove(node);

                        return true;
                    }
                }

                return false;
            }
            finally
            {
                Sync.ExitUpgradeableReadLock();
            }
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
        public bool TryGetValue(TDescId id, object key, out TValue value)
        {
            Sync.EnterReadLock();

            try
            {
                DescriptorContext dc;

                if (descriptors.TryGetValue(id, out dc))
                {
                    LinkedListNode<TValue> node;

                    if (dc.Values.TryGetValue(key, out node))
                    {
                        value = node.Value;

                        return true;
                    }
                }

                value = default(TValue);

                return false;
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        /// <summary>
        /// Adds a new item to the collection.  The keys will automatically be
        /// associated with this item.
        /// </summary>
        /// <param name="item">Item to add to the collection.</param>
        public void Add(TValue item)
        {
            Sync.EnterUpgradeableReadLock();

            try
            {
                var keys = new List<KeyValuePair<DescriptorContext, object>>();

                // Verify that there are no duplicate keys
                foreach (var descriptor in descriptors.Values)
                {
                    TDescId id;
                    object key;

                    key = descriptor.Descriptor.KeyExtractor(item);
                    id = descriptor.Descriptor.Identifier;

                    // add null keys only if permitted
                    if (null != key)
                    {
                        if (descriptor.Values.ContainsKey(key))
                        {
                            throw new ArgumentException(
                                string.Format("Duplicate key found for descriptor identifier: {0}, key: {1}", ((id == null) ? "(null)" : id.ToString()), key),
                                "id");
                        }

                        keys.Add(new KeyValuePair<DescriptorContext, object>(descriptor, key));
                    }
                    else if (descriptor.OmitNullKeys == false)
                    {
                        throw new ArgumentException("Null key for descriptor identifier: " + ((id == null) ? "(null)" : id.ToString()), "id");
                    }
                }

                Sync.EnterWriteLock();

                try
                {
                    // Create the linked list node
                    var node = values.AddFirst(item);

                    // Attach the node to each key
                    foreach (var key in keys)
                    {
                        key.Key.Values.Add(key.Value, node);
                    }
                }
                finally
                {
                    Sync.ExitWriteLock();
                }
            }
            finally
            {
                Sync.ExitUpgradeableReadLock();
            }
        }

        /// <summary>
        /// Removes all values and key mappings in this collection.
        /// </summary>
        public void Clear()
        {
            Sync.EnterWriteLock();

            try
            {
                values.Clear();

                foreach (var descriptor in descriptors.Values)
                {
                    descriptor.Values.Clear();
                }
            }
            finally
            {
                Sync.ExitWriteLock();
            }
        }

        /// <summary>
        /// Determines whether the specified item is present in the collection.
        /// </summary>
        /// <remarks>
        /// This lookup is done against the collection instead of the key mappings.  There is
        /// a linear cost to this lookup.
        /// </remarks>
        /// <param name="item">Value in the collection to lookup.</param>
        /// <returns>Returns true if the item is found; otherwise, false.</returns>
        public bool Contains(TValue item)
        {
            Sync.EnterReadLock();

            try
            {
                return values.Contains(item);
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        /// <summary>
        /// Copies the entire collection to a compatible one-dimensional array, 
        /// starting at the specified index of the target array.
        /// </summary>
        /// <param name="array">
        /// The one-dimensional array that is the destination of the elements copied 
        /// from the collection.
        /// </param>
        /// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
        public void CopyTo(TValue[] array, int arrayIndex)
        {
            Sync.EnterReadLock();

            try
            {
                values.CopyTo(array, arrayIndex);
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        /// <summary>
        /// Gets the number of elements in the collection.
        /// </summary>
        public int Count
        {
            get
            {
                Sync.EnterReadLock();

                try
                {
                    return values.Count;
                }
                finally
                {
                    Sync.ExitReadLock();
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether the collection is read-only. This property 
        /// always returns false, indicating that the collection can be updated.
        /// </summary>
        public bool IsReadOnly
        {
            get
            {
                return false;
            }
        }

        /// <summary>
        /// Adds multiple values to the collection.
        /// </summary>
        /// <param name="values">Enumeration of values to add.</param>
        public void AddRange(IEnumerable<TValue> values)
        {
            if (null != values)
            {
                Sync.EnterWriteLock();

                try
                {
                    foreach (var value in values)
                    {
                        Add(value);
                    }
                }
                finally
                {
                    Sync.ExitWriteLock();
                }
            }
        }

        /// <summary>
        /// Removes a value and key mappings from the collection.
        /// </summary>
        /// <param name="item">Value to remove from the collection.</param>
        /// <returns>Returns true if an item was removed; otherwise, false.</returns>
        public bool Remove(TValue item)
        {
            Sync.EnterUpgradeableReadLock();

            try
            {
                var node = values.Find(item);

                if (null != node)
                {
                    Remove(node);

                    return true;
                }

                return false;
            }
            finally
            {
                Sync.ExitUpgradeableReadLock();
            }
        }

        /// <summary>
        /// Removes a value and key mappings from the collection.
        /// </summary>
        /// <param name="node">Node in the linked list to remove.</param>
        private void Remove(LinkedListNode<TValue> node)
        {
            Sync.EnterWriteLock();

            try
            {
                foreach (var descriptor in descriptors.Values)
                {
                    LinkedListNode<TValue> target;
                    object key;
                    TDescId id;

                    key = descriptor.Descriptor.KeyExtractor(node.Value);
                    id = descriptor.Descriptor.Identifier;

                    // Attempt to quickly remove the node via a current key.

                    if (null != key)
                    {
                        if (descriptor.Values.TryGetValue(key, out target))
                        {
                            if (node == target)
                            {
                                descriptor.Values.Remove(key);

                                continue;
                            }
                        }
                    }

                    // Key not current or null, perform collection scan for node.

                    var pair = descriptor.Values.FirstOrDefault(p => p.Value == node);

                    if (pair.Value == node)
                    {
                        descriptor.Values.Remove(pair.Key);

                        continue;
                    }
                    else if (key != null)
                    {
                        // Impossible!!
                        throw new InvalidOperationException(
                            string.Format("Unable to remove element due to null key for key descriptor: {0}", id));
                    }
                    else if (descriptor.OmitNullKeys == false)
                    {
                        // Impossible!!
                        throw new InvalidOperationException(
                            string.Format("Null key found for non-null omitting key descriptor: {0}", id));
                    }
                }

                values.Remove(node);
            }
            finally
            {
                Sync.ExitWriteLock();
            }
        }

        /// <summary>
        /// Gets a typed enumerator for the values in the collection.
        /// </summary>
        /// <returns>Returns an enumerator of the values in the collection.</returns>
        public IEnumerator<TValue> GetEnumerator()
        {
            Sync.EnterReadLock();

            try
            {
                return values.GetEnumerator();
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        /// <summary>
        /// Gets an untyped enumerator for the values in the collection.
        /// </summary>
        /// <returns>Returns an enumerator of the values in the collection.</returns>
        IEnumerator IEnumerable.GetEnumerator()
        {
            Sync.EnterReadLock();

            try
            {
                return values.GetEnumerator();
            }
            finally
            {
                Sync.ExitReadLock();
            }
        }

        #region Support Classes

        /// <summary>
        /// Key descriptor wrapper class that pairs the key descriptor with
        /// the value lookup dictionary.
        /// </summary>
        private class DescriptorContext
        {
            /// <summary>
            /// Initializes a DescriptorContext.
            /// </summary>
            /// <param name="descriptor">Key descriptor to associate with the context.</param>
            public DescriptorContext(IKeyDescriptor<TDescId, TValue> descriptor)
            {
                Values = new Dictionary<object, LinkedListNode<TValue>>();
                Descriptor = descriptor;
            }

            /// <summary>
            /// Gets the key descriptor.
            /// </summary>
            public IKeyDescriptor<TDescId, TValue> Descriptor
            {
                get;
                private set;
            }

            /// <summary>
            /// Gets the value lookup dictionary.
            /// </summary>
            public Dictionary<object, LinkedListNode<TValue>> Values
            {
                get;
                private set;
            }

            /// <summary>
            /// Gets or sets a value indicating whether null keys are omitted.
            /// </summary>
            public bool OmitNullKeys
            {
                get;
                set;
            }

            /// <summary>
            /// Gets the string representation of this object.
            /// </summary>
            /// <returns>Returns the string representation of this object.</returns>
            public override string ToString()
            {
                return string.Format("({0}, OmitNullKeys={1})", Descriptor, OmitNullKeys);
            }
        }

        #endregion
    }

    /// <summary>
    /// Behavior options for MultiKeyCollection.
    /// </summary>
    public struct MultiKeyCollectionOptions<TDescId>
    {
        /// <summary>
        /// Gets or sets an array of key descriptors which omit null
        /// keys.
        /// </summary>
        public TDescId[] NullOmittingDescriptors
        {
            get;
            set;
        }
    }
}
