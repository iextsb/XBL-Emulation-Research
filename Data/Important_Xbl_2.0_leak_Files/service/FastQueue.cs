using System;
using System.Threading;

namespace xonline.common.service
{
    public class FastQueue
    {
        
        public FastQueue(int size) : this(size, true) {}
        public FastQueue(int size, bool fUseExceptions)
        {
            _rgItems = new Object[size];
            _iHead = 0;
            _iTail = 0;
            _cItems = 0;
            _iWriting = 0;
            _fUseExceptions = fUseExceptions;
            _rwlGrow = new ReaderWriterLock();
        }

        ~FastQueue()
        {
            for (int i = 0 ; i < _rgItems.Length; i++)
            {
                _rgItems[i] = null;
            }

            _rgItems = null;
        }

        public int Count
        {
            get
            {
                return _cItems;
            }
        }
        
        public bool Enqueue(Object o)
        {
            if (o == null)
            {
                if (_fUseExceptions)
                {
                    throw new ArgumentException("Cannot enqueue null value.");
                }
                else
                {
                    return false;
                }
            }
            
            bool fDone = false;
            
            while (!fDone)
            {
                // always get a reader lock so that we dont do anything while growing.
                _rwlGrow.AcquireReaderLock(-1);
                
                int iSlot = _iTail;
                if (iSlot == Interlocked.CompareExchange(ref _iTail, (iSlot + 1) % _rgItems.Length, iSlot))
                {
                    // we just incremented _iTail -- it should be safe to use the old slot.
                    if (null == Interlocked.CompareExchange(ref _rgItems[iSlot], o, null))
                    {
                        // we got our spot
                        fDone = true;
                    }
                    else
                    {
                        Grow();
                    }
                }
                
                _rwlGrow.ReleaseReaderLock();
            }

            // increment the count.
            Interlocked.Increment(ref _cItems);

            return true;
        }

        public Object Dequeue()
        {
            // test if there is an item available to satisfy this dequeue.
            int count = Interlocked.Decrement(ref _cItems);
            if (count < 0)
            {
                // undo the extraneous decrement.
                Interlocked.Increment(ref _cItems);

                if (_fUseExceptions)
                {
                    throw new InvalidOperationException("queue empty.");
                }
                else
                {
                    return null;
                }
            }
            
            Object o = null;
            
            while (o == null)
            {
                // always get a reader lock so that we dont do anything while growing.
                _rwlGrow.AcquireReaderLock(-1);
                
                int iSlot = _iHead;
                if (iSlot == Interlocked.CompareExchange(ref _iHead, (iSlot + 1) % _rgItems.Length, iSlot))
                {
                    // we just incremented _iHead -- iSlot should contain our item.     
                    o = Interlocked.Exchange(ref _rgItems[iSlot], null);

                    while (o == null)
                    {
                        // this happens if an enqueue has claimed this slot, but was interrupted before populating it.
                        // we know that the slot will be filled as soon as that thread resumes, so we yield to allow it.
                        Thread.Sleep(0);
                        o = Interlocked.Exchange(ref _rgItems[iSlot], null);
                    }
                }
                
                _rwlGrow.ReleaseReaderLock();
            }

            return o;
        }
        
        private void Grow()
        {
            // assumes reader lock is already held.

            // this is a fast check to determine if someone else is already doing the grow.  we dont want multiple calls to Grow to queue up and all succeed.
            if (1 == Interlocked.Increment(ref _iWriting))
            {
                // only the first increment actually writes

                // take the writer lock to prevent any Enqueues or Dequeues
                LockCookie lc = _rwlGrow.UpgradeToWriterLock(-1);

                // double the size of the array
                Object[] rgNew = new Object[_rgItems.Length * 2];

                int iNew = 0;
                _iTail = _iHead;

                // copy the old data.  we rebase _iHead at 0.            
                // there should be roughly _rgItems.Length elements in the list.
                for (; _iHead < _rgItems.Length; _iHead++)
                {
                    if (_rgItems[_iHead] != null)
                    {
                        rgNew[iNew] = _rgItems[_iHead];
                        iNew++;
                    }
                }
                for (_iHead = 0; _iHead < _iTail; _iHead++)
                {
                    if (_rgItems[_iHead] != null)
                    {
                        rgNew[iNew] = _rgItems[_iHead];
                        iNew++;
                    }
                }

                // update new members
                _rgItems = rgNew;
                _iHead = 0;
                _iTail = iNew;

                _rwlGrow.DowngradeFromWriterLock(ref lc);
            }

            Interlocked.Decrement(ref _iWriting);
        }

        private Object[] _rgItems;
        private int _iHead;
        private int _iTail;
        private int _cItems;
        private int _iWriting;
        private bool _fUseExceptions;
        private ReaderWriterLock _rwlGrow;
    }
}
