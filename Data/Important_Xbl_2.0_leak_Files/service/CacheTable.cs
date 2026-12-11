//
// CacheTable.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
//  This provides a size-limited cache that maintains size by purging the least used cache items.
//
//  To use it, simply instantiate CacheTable<K,V> in code, and either provide a delegate for resolving items 
//  on cache misses or use the TryGetValue/ContainsKey methods and the Add method to add missing items.
//
// Xbox Online Common Managed Code
// Xbox Online Service
//
// Author: Hoop Somuah (hsomu)
//
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using xonline.common.mgmt;

namespace xonline.common.service
{
    [ComVisible(false)]
    public interface IMeasurable
    {
        uint GetSize();
    }

    [ComVisible(false)]
    public delegate V ResolveCacheMissDelegate<K, V>(K key);

    /// <summary>
    /// Implements a fixed size LRU cache for data.
    /// </summary>
    /// <typeparam name="K">The type of the keys in the cache</typeparam>
    /// <typeparam name="V">The type of the values in the cache. V must implement IMeasurable to allow cache size to be measured</typeparam>
    /// <remarks>
    /// This class is very much like a special case dictionary. Items that have not been "touched" in a long time are removed from the Cache if it gets very large.
    /// </remarks>
    [ComVisible(false)]
    public class CacheTable<K, V>
        where V : IMeasurable
    {
        private readonly CacheTableCounters instanceCounter;
        private readonly Dictionary<K, CacheEntry<K, V>> table;
        private readonly LinkedList<K> mruList;
        private readonly ResolveCacheMissDelegate<K, V> itemResolver;
        private readonly Object _syncRoot;
        private uint _maxSize;
        private uint _size;

        /// <summary>
        /// Initializes a new instance of the CacheTable that doesn't resolve items when cache misses's occur.
        /// </summary>
        /// <param name="name">The name of the cache.</param>
        /// <param name="maxSize">The maximum size of the cache.</param>
        public CacheTable(string name, uint maxSize):this(name, maxSize, null){}

        /// <summary>
        /// Initializes a new instance of the CacheTable with an item resolver that is called on a cache miss.
        /// </summary>
        /// <param name="name">The name of the cache.</param>
        /// <param name="maxSize">The maximum size of the cache.</param>
        /// <param name="itemResolver">A delegate to a method that will get called when a cache miss occurs.</param>
        public CacheTable(string name, uint maxSize, ResolveCacheMissDelegate<K, V> itemResolver)
        {
            this.instanceCounter = CacheTableCounters.GetCounter(name);
            
            this._maxSize = maxSize;
            this.instanceCounter.InitializeCounter(maxSize);
            
            this._size = 0;
            
            this.table = new Dictionary<K, CacheEntry<K, V>>();
            this.mruList = new LinkedList<K>();
            this.itemResolver = itemResolver;
            this._syncRoot = new Object();
        }
	
        public Object SyncRoot
        {
            get { return _syncRoot; }
        }

        /// <summary>
        /// Gets the Maximum Size the Cache can grow to.
        /// </summary>
        /// <remarks>
        /// If an items is added to the cache after it reaches MaxSize or when Size + item.GetSize() > MaxSize, then
        /// the least used items in the cache are ejected to make room for the new entry.
        /// </remarks>
        public uint MaxSize
        {
            get { return this._maxSize; }
            set
            {
                lock (this._syncRoot)
                {
                    if (value < this._maxSize)
                    {
                        ShrinkCache(value);
                    }
                    long change = value - (long)this._maxSize;

                    this._maxSize = value;

                    this.instanceCounter.ChangeCacheMaxSize(change);
                }
            }
        }

        /// <summary>
        /// Gets the number of key/value pairs contained in the CacheTable
        /// </summary>
        public int Count
        {
            get { return table.Count; }
        }
	
        /// <summary>
        /// Gets the current size of the cache.
        /// </summary>
        /// <remarks>
        /// This is the sum of the values returned by calling IMeasurable.GetSize() on each item when items are inserted or changed.
        /// </remarks>
        public uint Size
        {
            get { return this._size; }
        }

        /// <summary>
        /// Updates the size of the cache.
        /// </summary>
        /// <remarks>
        /// amount to change the cache size by. If change is negative the cache size is reduced.
        /// 
        /// This method is not thread safe, lock on _syncRoot before calling it.
        /// </remarks>        
        void ChangeSize(long sizeChange, long countChange)
        {
            long newSize = this._size + sizeChange;
            
            Debug.Assert(newSize >= 0, "Size should never become negative!");
            
            Debug.Assert(countChange >= -this.table.Count, "Count should never become negative!");

            this._size = (uint)newSize;
            this.instanceCounter.ChangeCacheSize(sizeChange, countChange);
        }

        /// <summary>
        /// Clears all items form the cache.
        /// </summary>
        public void Flush()
        {
            lock (this._syncRoot)
            {
                ChangeSize(-this._size, -this.table.Count);

                this.table.Clear();
                this.mruList.Clear();
            }
        }

        /// <summary>
        /// Determines whether the Cache contains the specified key
        /// </summary>
        /// <param name="key">The key to locate in the Cache</param>
        /// <returns>true if the Cache contains an element with the specified key; otherwise, false</returns>
        /// <remarks>This method approaches an O(1) operation.</remarks>
        public bool ContainsKey(K key)
        {
            return table.ContainsKey(key);
        }

        /// <summary>
        /// Adds the specified key and value to the cache.
        /// </summary>
        /// <param name="key">The key of the element to add</param>
        /// <param name="data">The value of the element to add. The value can be a null reference (Nothing in Visual Basic) for reference types.</param>
        /// <returns></returns>
        public void Add(K key, V data)
        {
            if (key == null)
            {
                throw new ArgumentNullException("key");
            }
            lock (this._syncRoot)
            {
                if (table.ContainsKey(key))
                {
                    throw new ArgumentException("key already exists");
                }
                InternalAdd(key, data);
            }
        }

        /// <summary>
        /// Gets or sets the value associated with the specified key.
        /// </summary>
        /// <param name="key">The key of the value to get or set.</param>
        /// <returns>
        /// The value associated with the specified key. If the specified key is not found and there is no item resolver, a get operation throws a KeyNotFoundException. 
        /// A set operation creates a new element with the specified key if one doesn't exist, otherwise it replaces the exisitng entry and adjusts the cache size accordingly. 
        /// </returns>
        public V this[K key]
        {
            get
            {
                if (key == null)
                {
                    throw new ArgumentNullException("key", "The cache does not support null keys");
                }

                V value;
                if (InternalTryGetValue(key, out value))
                    return value;

                throw new KeyNotFoundException();
            }
            set
            {
                lock (this._syncRoot)
                {
                    CacheEntry<K, V> entry;

                    if (!this.table.TryGetValue(key, out entry))
                    {
                        InternalAdd(key, value);
                    }
                    else
                    {
                        /* replace existing entry in cache */
                        uint oldDataSize = entry.Data.GetSize();
                        uint dataSize = value.GetSize();

                        long sizeChange = dataSize - (long)oldDataSize;
                        if (sizeChange > 0)
                        {
                            EnsureCacheSize((uint)sizeChange);
                        }

                        ChangeSize(sizeChange, 0);
                        this.table[key].Data = value;
                        MakeMRU(entry);
                    }
                }
            }
        }

        /// <summary>
        /// Gets or sets the value associated with the specified key.
        /// </summary>
        /// <param name="key">The key of the value to get</param>
        /// <param name="value">When this method returns, contains the value associated with the specified key, if the key is found; otherwise, the default value for the type of the value parameter. This parameter is passed uninitialized.</param>
        /// <returns>true if the Cache contains an element with the specified key; otherwise, false.</returns>
        /// <remarks>
        /// This method combines the functionality of the ContainsKey method and the Item property.
        /// If the key is not found, then the value parameter gets the appropriate default value for the value type TValue; for example, 0 (zero) for integer types, false for Boolean types, and a null reference (Nothing in Visual Basic) for reference types.
        /// Use the TryGetValue method if you are not usign an item resolver and your code frequently attempts to access keys that are not in the cache. Using this method is more efficient than catching the KeyNotFoundException thrown by the Item property when there is a cache miss and no item resolver exists.
        /// </remarks>
        public bool TryGetValue(K key, out V value)
        {
            if (key == null)
            {
                throw new ArgumentNullException("key");
            }

            return InternalTryGetValue(key, out value);
        }

        /// <summary>
        /// Try to read cached data.
        /// </summary>
        /// <remarks>
        /// We're using a double-check lock pattern below to avoid locking on reads 
        /// although The FindExistingKey method will lock briefly if the key is found 
        /// to update the MRU list. 
        /// </remarks>
        private bool InternalTryGetValue(K key, out V value)
        {
            if (FindExistingEntry(key, out value))
            {
                this.instanceCounter.MarkCacheHit();
                return true;
            }
            else
            {
                if (itemResolver == null)
                {
                    value = default(V);
                    this.instanceCounter.MarkCacheMiss();
                    return false;
                }
                else
                {
                    lock (this._syncRoot)
                    {
                        if (FindExistingEntry(key, out value))
                        {
                            this.instanceCounter.MarkCacheHit();
                            return true;
                        }

                        value = itemResolver.Invoke(key);
                        this.InternalAdd(key, value);
                    }

                    this.instanceCounter.MarkCacheMiss();
                    return true;
                }
            }
        }

        /// <summary>
        /// Search for an item in the cache and if found, move ti to the front of the MRU 
        /// </summary>
        /// <param name="key">The key of the element to look up.</param>
        /// <param name="value">The value of the element if found.</param>
        /// <returns></returns>
        private bool FindExistingEntry(K key, out V value)
        {
            CacheEntry<K, V> entry;
            if (table.TryGetValue(key, out entry))
            {
                MakeMRU(entry);
                value = entry.Data;
                return true;
            }
            else
            {
                value = default(V);
                return false;
            }
        }

        /// <summary>
        /// Make the given CacheEntry the most recently used item in the mry list.
        /// </summary>
        /// <param name="entry">The enrty to bring to the front of the list.</param>
        private void MakeMRU(CacheEntry<K, V> entry)
        {
            /* Perf Note: It's not clear to me whether the cost of this lock is going to be more due to:
             *      A) The cost of acquiring and releasing the lock or
             *      B) The bottleneck created for cache reads. (This is a cache wide lock).
             */
            lock (this._syncRoot)
            {
                this.mruList.Remove(entry.MruNode);
                this.mruList.AddFirst(entry.MruNode);
            }
        }

        /// <summary>
        /// Add a new item to the Cache
        /// </summary>
        /// <param name="key">The key of the element to add</param>
        /// <param name="data">The value of the element to add. The value can be a null reference (Nothing in Visual Basic) for reference types.</param>
        /// <remarks>
        /// <para>
        /// This method is not thread safe, lock on _syncRoot before calling it.
        /// </para>
        /// <para>
        /// It might seem that compiler optimizations or processor 
        /// re-ordering will break the double-check lock pattern used before calling 
        /// this from the InternalTryGetValue method.
        /// (http://www.cs.umd.edu/~pugh/java/memoryModel/DoubleCheckedLocking.html)
        /// write re-ordering will NOT occur because the second write is not in the same 
        /// method and the Dictionary.Add method will not be inlined to bring it in 
        /// (it's already NGen compiled and it's a virtual call)
        /// </para>
        /// </remarks>
        private void InternalAdd(K key, V data)
        {
            uint dataSize = data.GetSize();
            EnsureCacheSize(dataSize);

            CacheEntry<K, V> entry = new CacheEntry<K, V>(key, data);
            
            this.ChangeSize(dataSize, 1);
            
            mruList.AddFirst(entry.MruNode);
            this.table.Add(key, entry);
        }

        /// <summary>
        /// Make sure the cache has enough space to grow by dataSize.
        /// If it doesn't,
        /// remove items from the end of the queue until there's enough space
        /// </summary>
        /// <param name="dataSize">size table should grow to acommodatey</param>
        /// <remarks>
        /// This method is not thread safe, lock on _syncRoot before calling it.
        /// </remarks>
        private void EnsureCacheSize(uint dataSize)
        {
            if (this._maxSize < (this._size + dataSize))
            {
                if (dataSize > this._maxSize)
                    throw new InvalidOperationException("data being inserted exceeds the maximum cache size");

                uint targetSize = this._maxSize - dataSize;
                ShrinkCache(targetSize);
            }
        }

        /// <summary>
        /// Purge some items from the cache to make room for new items or to acommodate a change in 
        /// MaxSize.
        /// </summary>
        /// <param name="targetSize">The size the cache needs to be reduced to</param>
        /// <remarks>
        /// This method is not thread safe, lock on _syncRoot before calling it.
        /// </remarks>
        private void ShrinkCache(uint targetSize)
        {
            uint sizeChange = 0;
            uint numPurges = 0;
            while (this._size - sizeChange > targetSize)
            {
                K lruKey = this.mruList.Last.Value;
                CacheEntry<K, V> lruEntry = this.table[lruKey];
                this.mruList.RemoveLast();
                this.table.Remove(lruKey);
                sizeChange += lruEntry.Data.GetSize();
                numPurges++;
            } 

            this.ChangeSize(-sizeChange, -numPurges);
        }

        class CacheEntry<KK, VV>
        {
            private LinkedListNode<KK> _mruNode;
            private VV _data;

            public CacheEntry(KK key, VV data)
            {
                this._data = data;
                this._mruNode = new LinkedListNode<KK>(key);
            }

            public LinkedListNode<KK> MruNode
            {
                get { return _mruNode; }
            }

            public VV Data
            {
                get { return _data; }
                set { _data = value; }
            }
        }
    }



    [ComVisible(false)]
    [XomPerformanceCounterCategoryAttr( "Common Cache Table", "XBox Online Cache", true )]
    public class CacheTableCounters : XomPerformanceCounterCategory
    {
        public void InitializeCounter(long maxSize)
        {
            this.CacheMaxSize.RawValue = maxSize;
            this.CacheUsePercentageBase.RawValue = maxSize;
            this.CacheTotalEntries.RawValue = 0;
            this.CacheSize.RawValue = 0;
            this.CacheHits.RawValue = 0;
            this.CacheMisses.RawValue = 0;
            this.CacheHitRatio.RawValue = 0;
            this.CacheHitRatioBase.RawValue = 0;
            this.CacheTurnoverRate.RawValue = 0;
            this.CacheUsePercentage.RawValue = 0;
        }

        public void ChangeCacheMaxSize(long change)
        {
            this.CacheMaxSize.RawValue += change;
            this.CacheUsePercentageBase.RawValue += change;
        }

        public void ChangeCacheSize(long sizeChange, long countChange)
        {
            this.CacheSize.RawValue += sizeChange;
            this.CacheUsePercentage.RawValue += sizeChange;

            this.CacheTotalEntries.RawValue += countChange;
            this.CacheTurnoverRate.RawValue += Math.Abs(countChange);
        }

        public void MarkCacheHit() { IncrementReads(true); }
        public void MarkCacheMiss() { IncrementReads(false); }
        public void UnMarkCacheHit() { DecrementReads(true); }
        public void UnMarkCacheMiss() { DecrementReads(false); }

        private void IncrementReads(bool isCacheHit)
        {
            if (isCacheHit)
            {
                this.CacheHits.Increment();
                this.CacheHitRatio.Increment();
            }
            else
            {
                this.CacheMisses.Increment();
            }

            this.CacheHitRatioBase.Increment();

            // protect from 32-bit overflow
            if (CacheHitRatioBase.RawValue > 0x70000000)
            {
                CacheHitRatio.RawValue >>= 16;
                CacheHitRatioBase.RawValue >>= 16;
            }
        }
        private void DecrementReads(bool wasCacheHit)
        {
            if (wasCacheHit)
            {
                this.CacheHits.Decrement();
                this.CacheHitRatio.Decrement();
            }
            else
            {
                this.CacheMisses.Decrement();
            }

            this.CacheHitRatioBase.Decrement();
        }

        public static CacheTableCounters GetCounter(string name)
        {
            return (CacheTableCounters)Counters.GetInstance(name);
        }

        static private CacheTableCounters Counters = new CacheTableCounters();

        [XomPerformanceCounterAttr("Cache Entries", "Number of entries in the cache", PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter CacheTotalEntries;

        [XomPerformanceCounterAttr("Cache Size", "Current cache size. This is the sum of the sizes of all the entries", PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter CacheSize;

        [XomPerformanceCounterAttr("Cache Maximum Size", "This is the maximum allowable cache size", PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter CacheMaxSize;

        [XomPerformanceCounterAttr("Cache Hits", "The total number of requests served from the cache", PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter CacheHits;

        [XomPerformanceCounterAttr("Cache Misses", "The number of failed cache requests", PerformanceCounterType.NumberOfItems64)]
        public PerformanceCounter CacheMisses;

        [XomPerformanceCounterAttr("Cache Hit Ratio", "The ratio of cache hits to cache misses", PerformanceCounterType.RawFraction)]
        public PerformanceCounter CacheHitRatio;

        [XomPerformanceCounterAttr("Cache Hit Ratio Base", "Base for the ratio of cache hits to cache misses", PerformanceCounterType.RawBase)]
        public PerformanceCounter CacheHitRatioBase;

        [XomPerformanceCounterAttr("Cache Turnover Rate", "The number of additions to and removals from the cache per second", PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter CacheTurnoverRate;

        [XomPerformanceCounterAttr("Cache Use Percentage", "Percentage of Cache That is filled", PerformanceCounterType.RawFraction)]
        public PerformanceCounter CacheUsePercentage;

        [XomPerformanceCounterAttr("Cache Use Percentage Base", "Base for percentage of Cache That is filled", PerformanceCounterType.RawBase)]
        public PerformanceCounter CacheUsePercentageBase;

    }
}
