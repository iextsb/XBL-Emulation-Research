using System;
using System.Threading;

namespace xonline.common.service
{    
    public class FastPool
    {
        public class PoolItem
        {
            public PoolItem()
            {
                _iLocked = 0;
                _o = null;
            }
            
            public int _iLocked;
            public Object _o;
        }

        public class WaitContext
        {
            public WaitContext()
            {
                _event = new ManualResetEvent(false);
            }
            
            public Object _o;
            public ManualResetEvent _event;
        }

        // using this constructor will create a pool that can be empty.
        // if Obtain() is called on an empty pool, an InvalidOperationException will be thrown.
        public FastPool(int size) : this(size, 0, true) {}

        // using this constructor will create a pool that can be empty.
        // if Obtain() is called on an empty pool, and fUseExceptions is false, null is returned.
        public FastPool(int size, bool fUseExceptions) : this(size, 0, fUseExceptions) {}

        // using this constructor will create a pool with an accompanying queue to store wait contexts.
        // if Obtain is called on an empty pool, the call will block until one of the pool items becomes available.
        public FastPool(int poolSize, int queueSize) : this(poolSize, queueSize, true) {}

        // using this constructor will create a pool with an accompanying queue to store wait contexts.
        // if Obtain is called on an empty pool, the call will block until one of the pool items becomes available.
        // if Obtain() is called on an empty pool, and fUseExceptions is false, null is returned.
        public FastPool(int poolSize, int queueSize, bool fUseExceptions)
        {
            _iSize = poolSize;
            _iLastInserted = 0;
            _iLastObtained = 0;
            _fUseExceptions = fUseExceptions;
            _rgItems = new PoolItem[_iSize];

            if (queueSize != 0)
            {
                _waitQueue = new FastQueue(queueSize, fUseExceptions);
            }
            else
            {
                _waitQueue = null;
            }

            for (int i = 0; i < _iSize; i++)
            {
                _rgItems[i] = new PoolItem();
            }
        }

        ~FastPool()
        {
            for (int i = 0; i < _iSize; i++)
            {
                _rgItems[i]._o = null;
                _rgItems[i] = null;
            }
        }

        public bool Insert(Object o)
        {
            if (o == null)
            {
                if (_fUseExceptions)
                {
                    throw new ArgumentException("object cannot be null.");
                }
                else
                {
                    return false;
                }
            }

            if (_waitQueue != null)
            {
                if (_fUseExceptions)
                {
                    try
                    {
                        WaitContext wc = (WaitContext)_waitQueue.Dequeue();

                        // there is a context waiting on a free object.  we have one.
                        wc._o = o;
                        wc._event.Set();

                        // this object is transferred to the wait context and does not go back into the pool at this time.
                        return true;
                    }
                    catch (InvalidOperationException)
                    {
                        // do nothing.
                    }
                }
                else
                {
                    WaitContext wc = (WaitContext)_waitQueue.Dequeue();

                    if (wc != null)
                    {
                        // there is a context waiting on a free object.  we have one.
                        wc._o = o;
                        wc._event.Set();

                        // this object is transferred to the wait context and does not go back into the pool at this time.
                        return true;
                    }
                }
            }

            // a good place to start.
            int iSlot = _iLastObtained;
            int slotsChecked = 0;
            bool fInserted = false;

            while (slotsChecked < _iSize)
            {
                // is it unlocked?
                if (0 == Interlocked.Exchange(ref _rgItems[iSlot]._iLocked, 1))
                {
                    // now we have this slot locked.
                    
                    // is it empty?
                    if (_rgItems[iSlot]._o == null)
                    {
                        // take it.
                        _rgItems[iSlot]._o = o;
                        fInserted = true;
                    }
                    
                    // unlock the slot either way
                    _rgItems[iSlot]._iLocked = 0;
                }

                // did we find a slot?
                if (fInserted)
                {
                    // do this while unlocked.  the next person to call obtain will find an unlocked slot filled with this item.
                    _iLastInserted = iSlot;

                    // we're done!
                    break;
                }

                // next slot
                iSlot = (iSlot + 1) % _iSize;
                ++slotsChecked;
            }

            if (!fInserted)
            {
                // cycled the pool and found no unlocked free slots.
                if (_fUseExceptions)
                {
                    throw new InvalidOperationException("pool full");
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        public Object Obtain()
        {
            Object o = null;
            
            // a good place to start.
            int iSlot = _iLastInserted;
            int slotsChecked = 0;

            while (slotsChecked < _iSize)
            {
                // is it unlocked?
                if (0 == Interlocked.Exchange(ref _rgItems[iSlot]._iLocked, 1))
                {
                    // now we have this slot locked.
                    
                    // is it filled?
                    if (_rgItems[iSlot]._o != null)
                    {
                        // empty it.
                        o = _rgItems[iSlot]._o;
                        _rgItems[iSlot]._o = null;
                    }
                    
                    // unlock the slot either way
                    _rgItems[iSlot]._iLocked = 0;
                }

                // did we obtain an item?
                if (o != null)
                {
                    // do this while unlocked.  the next person to call insert will find this unlocked slot that is empty.
                    _iLastObtained = iSlot;

                    // we're done!
                    break;
                }

                // next slot (traverse backwards)
                iSlot = (iSlot +_iSize - 1) % _iSize;
                ++slotsChecked;
            }

            if (o == null)
            {
                if (_waitQueue != null)
                {
                    // cycled the pool and found no unlocked free slots.
                    WaitContext wc = new WaitContext();

                    // put context on the queue and wait for an object to become free                
                    _waitQueue.Enqueue(wc);
                    wc._event.WaitOne();

                    // context now contains the free object.
                    o = wc._o;
                }
                else
                {
                    if (_fUseExceptions)
                    {
                        throw new InvalidOperationException("pool empty");
                    }
                    else
                    {
                        return null;
                    }
                }
            }

            return o;
        }

        private PoolItem[] _rgItems;
        private int _iLastInserted;
        private int _iLastObtained;
        private int _iSize;
        private bool _fUseExceptions;
        private FastQueue _waitQueue;
        
    }
}
