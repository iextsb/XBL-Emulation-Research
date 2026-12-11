using System.Threading;

// Suppressing the warning for volatile being used as ref because it is in the allowed situation of being
// used for the Interlocked class.  See http://msdn.microsoft.com/en-us/library/4bw5ewxy.aspx (Compiler Warning CS0420)
#pragma warning disable 420

// Lock free stack implementation.  This implementation only works as managed code, as it relies on the GC memory allocator semantics
//   of not reusing a memory address for an object until it is no longer referenced by any running code.  To understand why
//   this is necessary, perform a search on The ABA problem to see the inherent issues around lock free data structures.  
//   In native implemenations, the recommendation is to use the InterlockedXXSList functions, as they implement the right 
//   lock free semantics in native code.
namespace xonline.common.service
{
    public sealed class LockFreeStack<T>
    {
        volatile Entry _listHead;

        public T Pop()
        {
            Entry head;

            do
            {
                head = _listHead;
                if (head == null)
                {
                    return default(T);
                }
            } while (head != Interlocked.CompareExchange(ref _listHead, head.Next, head));

            return head.Member;
        }

        public void Push(T o)
        {
            Entry head;
            Entry newHead = new Entry(o);

            do
            {
                head = _listHead;
                newHead.Next = head;
            } while (head != Interlocked.CompareExchange(ref _listHead, newHead, head));
        }

        public bool IsEmpty
        {
            get { return _listHead == null; }
        }

        class Entry
        {
            T _member;
            Entry _next;

            public Entry(T o)
            {
                _member = o;
            }

            public T Member
            { get { return _member; } }

            public Entry Next
            {
                get { return _next; }
                set { _next = value; }
            }
        }
    }
}