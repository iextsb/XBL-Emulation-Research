using System;
using System.Collections.Generic;

#pragma warning disable 0420 //a reference to a volatile field will not be treated as volatile

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// A queue that will only return items placed in it after a certain amount of time has elapsed for that item.
    /// This queue is thread-safe.
    /// </summary>
    public class TimedQueue<ObjectType>
    {
        /// <summary>
        /// A object placed in the queue will never be returned until at least this amount of time has passed.
        /// </summary>
        public TimeSpan MinimumReuseTime=new TimeSpan(0,0,0);

        /// <summary>
        /// Minumum number of objects to keep in the cache at any given time before any can be returned.
        /// </summary>
        public uint MinimumQueueSize=0;

        /// <summary>
        /// Maximum number of entries to allow into the queue, after which more more are ignored.
        /// </summary>
        public uint MaximumQueueSize=uint.MaxValue;

        /// <summary>
        /// Returns the number of objects in the queue.
        /// </summary>
        public uint Count
        {
            get {return (uint)cache.Count+(uint)cachedReadyListCount;}
        }

        /// <summary>
        /// Pre-caches a list of ready objects so they can be popped without a lock.
        /// The downside is if settings are changed, any objects in the cache that do not comply with the new settings will be returned.
        /// </summary>
        public bool UseCachedReadyList=true;

        /// <summary>
        /// Returns an object from the queue that is older than MinimumReuseTime.
        /// If no object is old enough, then null or 0 is returned.
        /// </summary>
        public ObjectType PopFront()
        {
            //first see if we can grab some from the cached ready list, so we don't have to take the lock
            ObjectType obj=PopFromReadyCache();
            if (obj!=null && !obj.Equals(default(ObjectType)))
            {
                return obj;
            }

            //none were ready, so take the lock
            lock (cache)
            {
                //check the cache again, as someone may have held the lock before us and already refilled it
                obj=PopFromReadyCache();
                if (obj!=null && !obj.Equals(default(ObjectType)))
                {
                    return obj;
                }

                //refill the ready cache
                int newCacheCount=0;
                while (newCacheCount<cachedReadyList.Length && Count>MinimumQueueSize && (DateTime.UtcNow-cache.First.Value.LastUseTime)>MinimumReuseTime)
                {
                    ObjectType ret=cache.First.Value.Object;
                    cache.RemoveFirst();

                    cachedReadyList[newCacheCount]=ret;
                    ++newCacheCount;
                }

                ++cachedReadyCycle;
                cachedReadyListCount=newCacheCount; //this "activates" the new ready list (since before it was 0)
            }

            //none were ready
            return PopFromReadyCache();
        }

        //pops an item from the lockless already-ready cache if possible, else returns 0 or null
        private ObjectType PopFromReadyCache()
        {
            while (UseCachedReadyList)
            {
                //here is what we think we are using
                int cycleISaw=cachedReadyCycle;
                int countISaw=cachedReadyListCount;
                if (countISaw<=0)
                {
                    break;
                }

                int cacheUseIndex=countISaw-1;
                ObjectType cacheUseEntry=cachedReadyList[cacheUseIndex];

                if (cachedReadyCycle!=cycleISaw)
                {
                    continue;
                }

                //now try to change the count to "say we are using it"
                int whatWasThere=System.Threading.Interlocked.CompareExchange(ref cachedReadyListCount, countISaw-1, countISaw);
                if (whatWasThere==countISaw)
                {
                    return cacheUseEntry;
                }
            }

            //none in cache
            return default(ObjectType);
        }

        /// <summary>
        /// Adds an object to the queue.  Returns false if the queue was full.
        /// </summary>
        public bool PushBack(ObjectType obj)
        {
            QueueEntry ce=new QueueEntry();
            ce.LastUseTime=DateTime.UtcNow;
            ce.Object=obj;

            lock (cache)
            {
                if (Count<MaximumQueueSize)
                {
                    cache.AddLast(ce);
                    return true;
                }
            }

            return false;
        }

        //internals
        private class QueueEntry
        {
            public DateTime    LastUseTime;
            public ObjectType  Object;
        };

        LinkedList<QueueEntry> cache=new LinkedList<QueueEntry>(); //the main queue

        ObjectType []cachedReadyList=new ObjectType[100]; //objects pre-pulled from the front of the queue that are ready to be returned now
        volatile int cachedReadyListCount=0;
        volatile int cachedReadyCycle=0;
    };
}
