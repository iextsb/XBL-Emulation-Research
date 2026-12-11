using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

namespace ServerTestFramework.LiveService.Auth
{
    public class KerbStoreGeneric
    {
        private int WaitTimeInMs        = 0;
        private int MaxItems            = 1000;
        private object lockMe              = new object();
        private WaitingQueue items;

        /*
        private WaitingQueue machineAccounts;
        private WaitingQueue userAccounts;
        private WaitingQueue tgts;
        private WaitingQueue serviceResults;
        */

        public KerbStoreGeneric (int WaitTimeInMs, int MaxItems)
        {
            this.WaitTimeInMs = WaitTimeInMs;
            this.MaxItems = MaxItems;
            items = new WaitingQueue(MaxItems, WaitTimeInMs);
        }

        public int NumValidItems
        {
            get
            {
                return items.NumValidItems;
            }
        }

        public int NumWaitingItems
        {
            get
            {
                return items.NumWaitingItems;
            }
        }

        /// <summary>
        /// Adds item to store
        /// </summary>
        /// <param name="item"></param>
        public void Add (object item)
        {
            lock(lockMe)
            {
                items.Enqueue(item);
            }
        }

        /// <summary>
        /// Gets item but leaves it in the store
        /// </summary>
        /// <returns></returns>
        public object Get ()
        {
            lock(lockMe)
            {
                // Remove
                object item = items.Dequeue();

                // And put back
                if(item != null)
                    items.Enqueue(item);

                return item;
            }
        }

        /// <summary>
        /// Gets item from store and removes it
        /// </summary>
        /// <returns></returns>
        public object Pop ()
        {
            lock(lockMe)
            {
                // Remove
                return items.Dequeue();
            }
        }

        public bool Valid ()
        {
            lock(lockMe)
                return items.Valid();
        }
    }

    public class WaitingQueue
    {
        private Queue items;
        private Queue waiting;
        private int maxItems;
        private int waitMSec;

        public WaitingQueue (int maxItems, int waitMSec)
        {
            this.items = new Queue(maxItems);
            this.waiting = new Queue(maxItems);
            this.maxItems = maxItems;
            this.waitMSec = waitMSec;
        }

        public int NumValidItems
        {
            get
            {
                return items.Count;
            }
        }

        public int NumWaitingItems
        {
            get
            {
                return waiting.Count;
            }
        }

        public void Enqueue (object o)
        {
            PumpWaitingItems();

            if(maxItems == -1 || items.Count + waiting.Count < maxItems)
            {
                if(waitMSec == 0)
                    items.Enqueue(o);
                else
                    waiting.Enqueue(new WaitingItem(o, waitMSec));
            }
        }

        public object Dequeue ()
        {
            PumpWaitingItems();

            if(items.Count > 0)
                return items.Dequeue();

            return null;
        }

        private void PumpWaitingItems ()
        {
            while(waiting.Count > 0 && DateTime.Now >= ((WaitingItem)waiting.Peek()).ValidAt)
                items.Enqueue(((WaitingItem)waiting.Dequeue()).Item);
        }

        public bool Valid ()
        {
            object[] ia = items.ToArray();
            object[] wa = waiting.ToArray();

            for(int i = 0; i < ia.Length; i++)
            {
                // Make sure there are no duplicates
                for(int j = i+1; j < ia.Length; j++)
                    Debug.Assert(ia[i] != ia[j]);

                // Make sure there is no duplicate item in the waiting queue
                for(int j = 0; j < wa.Length; j++)
                    Debug.Assert(ia[i] != wa[j]);
            }

            return true;
        }
    }

    public class WaitingItem
    {
        public object Item;
        public DateTime ValidAt = DateTime.MinValue;

        public WaitingItem (object item)
        {
            this.Item = item;
        }

        public WaitingItem (object item, DateTime validAt) : this(item)
        {
            this.ValidAt = validAt;
        }

        public WaitingItem (object item, int waitMSec) : this(item)
        {
            this.ValidAt = DateTime.Now + new TimeSpan(0, 0, 0, 0, waitMSec);
        }
    }

    public class KerbStore<T> where T: class
    {
        private int             WaitTimeInMs        = 0;
        private int             MaxItems            = 1000;
        private object          lockMe              = new object();
        private WaitingQueue<T> items;

        /*
        private WaitingQueue machineAccounts;
        private WaitingQueue userAccounts;
        private WaitingQueue tgts;
        private WaitingQueue serviceResults;
        */

        public KerbStore(int WaitTimeInMs, int MaxItems)
        {
            this.WaitTimeInMs = WaitTimeInMs;
            this.MaxItems = MaxItems;
            items = new WaitingQueue<T>(MaxItems, WaitTimeInMs);
        }

        public int NumValidItems
        { 
            get 
            {
                return items.NumValidItems;
            }
        }

        public int NumWaitingItems
        {
            get
            {
                return items.NumWaitingItems;
            }
        }

        /// <summary>
        /// Adds item to store
        /// </summary>
        /// <param name="item"></param>
        public void Add(T item)
        {
            lock (lockMe)
            {
                items.Enqueue(item);
            }
        }

        /// <summary>
        /// Gets item but leaves it in the store
        /// </summary>
        /// <returns></returns>
        public T Get()
        {
            lock (lockMe)
            {
                // Remove
                T item = items.Dequeue();

                // And put back
                if (item != null)
                    items.Enqueue(item);

                return item;
            }
        }

        /// <summary>
        /// Gets item from store and removes it
        /// </summary>
        /// <returns></returns>
        public T Pop()
        {
            lock (lockMe)
            {
                // Remove
                return items.Dequeue();
            }
        }

        public bool Valid()
        {
            lock (lockMe)
                return items.Valid();
        }
    }

    public class WaitingQueue<T>
        where T: class
    {
        private Queue<T> items;
        private Queue<WaitingItem<T>> waiting;
        private int maxItems;
        private int waitMSec;

        public WaitingQueue(int maxItems, int waitMSec)
        {
            this.items = new Queue<T>(maxItems);
            this.waiting = new Queue<WaitingItem<T>>(maxItems);
            this.maxItems = maxItems;
            this.waitMSec = waitMSec;
        }

        public int NumValidItems
        {
            get
            {
                return items.Count;
            }
        }

        public int NumWaitingItems
        {
            get
            {
                return waiting.Count;
            }
        }

        public void Enqueue(T o)
        {
            PumpWaitingItems();

            if (maxItems == -1 || items.Count + waiting.Count < maxItems)
            {
                if (waitMSec == 0)
                    items.Enqueue(o);
                else
                    waiting.Enqueue(new WaitingItem<T>(o, waitMSec));
            }
        }

        public T Dequeue()
        {
            PumpWaitingItems();

            if (items.Count > 0)
                return items.Dequeue();

            return null;
        }

        private void PumpWaitingItems()
        {
            while (waiting.Count > 0 && DateTime.Now >= waiting.Peek().ValidAt)
                items.Enqueue(waiting.Dequeue().Item);
        }

        public bool Valid()
        {
            T[] ia = items.ToArray();
            WaitingItem<T>[] wa = waiting.ToArray();

            for (int i = 0; i < ia.Length; i++)
            {
                // Make sure there are no duplicates
                for (int j = i+1; j < ia.Length; j++)
                    Debug.Assert(ia[i] != ia[j]);

                // Make sure there is no duplicate item in the waiting queue
                for (int j = 0; j < wa.Length; j++)
                    Debug.Assert(ia[i] != wa[j]);
            }

            return true;
        }
    }


    public class WaitingItem<T>
    {
        public T Item;
        public DateTime ValidAt = DateTime.MinValue;

        public WaitingItem(T item)
        {
            this.Item = item;
        }

        public WaitingItem(T item, DateTime validAt) : this(item)
        {
            this.ValidAt = validAt;
        }

        public WaitingItem(T item, int waitMSec) : this(item)
        {
            this.ValidAt = DateTime.Now + new TimeSpan(0, 0, 0, 0, waitMSec);
        }
    }
}
