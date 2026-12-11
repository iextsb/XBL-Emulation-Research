using System;
using System.Threading;

// Suppressing the warning for volatile being used as ref because it is in the allowed situation of being
// used for the Interlocked class.  See http://msdn.microsoft.com/en-us/library/4bw5ewxy.aspx (Compiler Warning CS0420)
#pragma warning disable 420

// Lock free queue implementation.  This implementation only works as managed code, as it relies on the GC memory allocator semantics
//   of not reusing a memory address for an object until it is no longer referenced by any running code.  To understand why
//   this is necessary, perform a search on The ABA problem to see the inherent issues around lock free data structures.  
//   In native implemenations, the recommendation is to use the InterlockedXXSList functions, as they implement the right 
//   lock free semantics in native code.
namespace xonline.common.service
{
    public sealed class LockFreeQueue<T>
    {
        volatile Entry _head;
        volatile Entry _tail;
        bool _fUseExceptions;
        int _count;
        
        public LockFreeQueue() : this(true)
        {
        }
        public LockFreeQueue(bool fUseExceptions)
        {
            _head = new Entry();
            _tail = _head;
            _fUseExceptions = fUseExceptions;
            _count = 0;
        }

        public void Enqueue(T item)
        {
            Entry newNode = new Entry();
            newNode.Member = item;

            while (true)
            {
                Entry oldTail = _tail;
                Entry oldTailNext = oldTail.Next;

                if (_tail == oldTail)
                {
                    if (oldTailNext == null)
                    {
                        if (oldTailNext == Interlocked.CompareExchange(ref oldTail.Next, newNode, oldTailNext))
                        {
                            Interlocked.CompareExchange(ref _tail, newNode, oldTail);
                            Interlocked.Increment(ref _count);
                            return;
                        }
                    }
                    else
                    {
                        Interlocked.CompareExchange(ref _tail, oldTailNext, oldTail);
                    }
                }
            }
        }

        public bool TryDequeue(out T item)
        {
            while (true)
            {
                Entry oldHead = _head;
                Entry oldTail = _tail;
                Entry oldHeadNext = oldHead.Next;

                if (oldHead == _head)
                {
                    if (oldHead == oldTail)
                    {
                        if (oldHeadNext == null)
                        {
                            item = default(T);
                            return false;
                        }
                        
                        Interlocked.CompareExchange(ref _tail, oldHeadNext, oldTail);
                    }
                    else
                    {
                        item = oldHeadNext.Member;
                        if (oldHead == Interlocked.CompareExchange(ref _head, oldHeadNext, oldHead))
                        {
                            Interlocked.Decrement(ref _count);
                            return true;
                        }
                    }
                }
            }
        }

        public T Dequeue()
        {
            T result;
            
            bool fFound = TryDequeue(out result);
            
            if (_fUseExceptions && !fFound)
            {
                throw new InvalidOperationException("queue empty.");
            }
            
            return result;
        }

        public int Count
        {
            get { return _count; }
        }
        
        class Entry
        {
            public T Member;
            public volatile Entry Next;
        }
    }
}

