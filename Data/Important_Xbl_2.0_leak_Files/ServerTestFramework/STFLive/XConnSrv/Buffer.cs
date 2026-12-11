using System;
using System.Threading;
using System.Runtime.InteropServices;


namespace ServerTestFramework.LiveService.XConnSrv
{
    // The purpose of this class is to provide byte buffers that may be frequently
    // pinned (and for long periods) without confusing the garbage collector.  The garbage collector
    // has a hard time with pinned objects and will frequently decide not to collapse memory
    // if it is too fragmented with pinned objects.  This can lead to a state where it never
    // collapses memory, quickly exhausting all the memory on a machine.
    //
    // The buffers provided by this class come out of large byte arrays.  They're
    // large enough that they get allocated on the "large object" heap, which is an additional heap
    // used by the framework to allocate large objects on, preventing them from having to be moved during
    // compaction of the regular heap.  Since large objects are never relocated anyway, pinning them
    // has no effect on garbage collection.
    //
    // Note that the buffer will not be zeroed when you get it.
    //
    // You must free the buffer or your app will leak!  It won't get garbage collected - a list is maintained
    // of all in-use buffers.
    public sealed class PinnableBuffer
    {
        private PinnableBuffer(BackingBuffer arb, int i, int cb)
        {
            this.arb = arb;
            this.i = i;
            this.cb = cb;
        }

        public byte[] Buffer
        {
            get
            {
                return arb.Buffer;
            }
        }

        // Note: Buffer is always the whole buffer.  Pointer already has Index added in.
        public unsafe byte* Pointer
        {
            get
            {
                return arb.Pointer + i;
            }
        }

        public int Index
        {
            get
            {
                return i;
            }
        }

        public int Length
        {
            get
            {
                return cb;
            }
        }

        public void Free()
        {
            if(cb == 0)
                return;

            try
            {
                if (ProtocolConnectionBase.s_fCountersInitialized)
                {
                    ProtocolConnectionCounters.Total.FreeBytes.IncrementBy(cb);
                }
            }
            catch
            {
                // ignore if counters are not installed
                ProtocolConnectionBase.s_fCountersInitialized = false;
            }

            lock(arb)
            {
                fAllocated = false;

                PinnableBuffer pNextChanged = null;
                PinnableBuffer pPrevChanged = null;

                if(pNext != null && !pNext.fAllocated)
                {
                    pNext.i = i;
                    pNext.cb += cb;
                    cb = 0;

                    pNext.pPrev = pPrev;
                    if(pPrev != null)
                        pPrev.pNext = pNext;

                    pNextChanged = pNext;
                }

                if(pPrev != null && !pPrev.fAllocated)
                {
                    pPrev.cb += pPrev.pNext.cb;
                    pPrev.pNext.cb = 0;

                    pPrev.pNext = pPrev.pNext.pNext;
                    if(pPrev.pNext != null)
                        pPrev.pNext.pPrev = pPrev;

                    pPrevChanged = pPrev;
                }

                arb.AdjustInFree(pNextChanged);
                arb.AdjustInFree(pPrevChanged);
                arb.AddToFree(this);

                arb.TryClaim();
            }
        }


        private readonly BackingBuffer arb;
        private volatile int i;
        private volatile int cb;

        private PinnableBuffer pNext;
        private PinnableBuffer pPrev;
        private PinnableBuffer pNextFree;
        private PinnableBuffer pPrevFree;

        private bool fAllocated;


        // static interface

        static PinnableBuffer()
        {
            // start with one backing buffer
            s_lBuffers = new BackingBuffer();
            s_pFirstOptimalBuffer = s_lBuffers;

            // default optimal buffer size: 256 bytes
            s_cbOptimalSize = 256;
        }

        public static PinnableBuffer Alloc(int cb)
        {
            // make them always dword-aligned
            cb = (cb + 3) & 0x7ffffffc;

            if(cb > BackingBuffer.BackingBufferSize)
                throw new ArgumentException("Requested PinnableBuffer size of " + cb.ToString() +
                    " exceeds BackingBuffer size of " + BackingBuffer.BackingBufferSize + " bytes.", "cb");
            if(cb < 0)
                throw new ArgumentException("Negative-size buffer requested.", "cb");
            if(cb == 0)
                return new PinnableBuffer(s_lBuffers, 0, 0);

            BackingBuffer pCur = s_lBuffers;
            if(cb >= s_cbOptimalSize)
                pCur = s_pFirstOptimalBuffer;

            while(true)
            {
                PinnableBuffer oPB = pCur.TryGetBuffer(cb);
                if(oPB != null)
                    return oPB;

                pCur = pCur.Next;
            }
        }

        public static int OptimalSize
        {
            get
            {
                return s_cbOptimalSize;
            }

            set
            {
                lock(s_lBuffers)
                {
                    lock(typeof(BackingBuffer))
                    {
                        s_cbOptimalSize = (value + 3) & 0x7ffffffc;
                        s_pFirstOptimalBuffer = s_lBuffers;
                        s_fFirstOptimalUnclaimed = !s_lBuffers.CanClaim;
                    }
                }
            }
        }

        private static int s_cbOptimalSize;


        // backing buffers
        private readonly static BackingBuffer s_lBuffers;
        private static BackingBuffer s_pFirstOptimalBuffer;
        private static bool s_fFirstOptimalUnclaimed;


        private class BackingBuffer
        {
            public BackingBuffer() :
                this(null)
            { }

            public const uint BackingBufferSize = 460800;    // 450k -> 2^11 * 3^2 * 5^2

            public BackingBuffer(BackingBuffer oPrev)
            {
                if(oPrev != null)
                    nBuffer = oPrev.nBuffer + 1;

                syNext = new object();

                arb = new byte[BackingBufferSize];  // 450k -> 2^11 * 3^2 * 5^2
                try
                {
                    if (ProtocolConnectionBase.s_fCountersInitialized)
                    {
                        ProtocolConnectionCounters.Total.FreeBytes.IncrementBy(arb.Length);
                        ProtocolConnectionCounters.Total.BackingBuffers.Increment();
                    }
                }
                catch
                {
                    // ignore if counters are not installed
                    ProtocolConnectionBase.s_fCountersInitialized = false;
                }

                lFree = new PinnableBuffer(this, 0, arb.Length);

                // just pin it and get it over with, consumers won't have to pin it themselves
                harb = GCHandle.Alloc(arb, GCHandleType.Pinned);
                parb = Marshal.UnsafeAddrOfPinnedArrayElement(arb, 0);
            }

            ~BackingBuffer()
            {
                if(harb.IsAllocated)
                    harb.Free();
            }

            public byte[] Buffer
            {
                get
                {
                    return arb;
                }
            }

            public unsafe byte* Pointer
            {
                get
                {
                    byte* parbx = (byte*) (void*) parb;
                    GC.KeepAlive(this);     // per FxCop, not sure if it's necessary
                    return parbx;
                }
            }

            public int BufferNumber
            {
                get
                {
                    return nBuffer;
                }
            }

            // call while lock held on BackingBuffer
            public bool CanClaim
            {
                get
                {
                    return (lFree == null ? 0 : lFree.cb) >= s_cbOptimalSize;
                }
            }

            // call while lock held on BackingBuffer
            public void TryClaim()
            {
                if(CanClaim && (s_pFirstOptimalBuffer.BufferNumber > nBuffer || s_fFirstOptimalUnclaimed))
                    lock(typeof(BackingBuffer))
                        if(CanClaim && (s_pFirstOptimalBuffer.BufferNumber > nBuffer || s_fFirstOptimalUnclaimed))
                        {
                            s_pFirstOptimalBuffer = this;
                            s_fFirstOptimalUnclaimed = false;
                        }
            }

            public PinnableBuffer TryGetBuffer(int cb)
            {
                if(!Monitor.TryEnter(this))
                    return null;

                try
                {
                    if(lFree == null || lFree.Length < cb)
                        return null;

                    try
                    {
                        if (ProtocolConnectionBase.s_fCountersInitialized)
                        {
                            ProtocolConnectionCounters.Total.FreeBytes.IncrementBy(-cb);
                        }
                    }
                    catch
                    {
                        // ignore if counters are not installed
                        ProtocolConnectionBase.s_fCountersInitialized = false;
                    }

                    PinnableBuffer oPB;
                    if(lFree.cb == cb)
                    {
                        oPB = lFree;
                        lFree = lFree.pNextFree;
                        if(lFree != null)
                            lFree.pPrevFree = null;
                        oPB.pNextFree = null;
                    }
                    else
                    {
                        oPB = new PinnableBuffer(this, lFree.i + lFree.cb - cb, cb);
                        oPB.pPrev = lFree;
                        oPB.pNext = lFree.pNext;
                        lFree.pNext = oPB;
                        if(oPB.pNext != null)
                            oPB.pNext.pPrev = oPB;
                        lFree.cb -= cb;
                    }
                    oPB.fAllocated = true;

                    AdjustInFree(lFree);

                    if(object.ReferenceEquals(this, s_pFirstOptimalBuffer) && !s_fFirstOptimalUnclaimed && !CanClaim)
                        lock(typeof(BackingBuffer))
                            if(object.ReferenceEquals(this, s_pFirstOptimalBuffer))
                                s_fFirstOptimalUnclaimed = true;

                    TryClaim();

                    return oPB;
                }
                finally
                {
                    Monitor.Exit(this);
                }
            }

            // call while BackingBuffer is locked
            public void AdjustInFree(PinnableBuffer oPB)
            {
                if(oPB == null)
                    return;

                if(oPB.cb == 0 || (oPB.pPrevFree != null && oPB.pPrevFree.cb < oPB.cb) || (oPB.pNextFree != null && oPB.pNextFree.cb > oPB.cb))
                {
                    if(oPB.pPrevFree == null)
                        lFree = oPB.pNextFree;
                    else
                        oPB.pPrevFree.pNextFree = oPB.pNextFree;
                    if(oPB.pNextFree != null)
                        oPB.pNextFree.pPrevFree = oPB.pPrevFree;
                }
                else
                    return;

                if(oPB.cb == 0)
                    return;

                PinnableBuffer pCur = oPB;
                while(pCur.pPrevFree != null && pCur.pPrevFree.cb < oPB.cb)
                    pCur = pCur.pPrevFree;
                if(!object.ReferenceEquals(oPB, pCur))
                {
                    oPB.pPrevFree = pCur.pPrevFree;
                    oPB.pNextFree = pCur;

                    if(oPB.pPrevFree == null)
                        lFree = oPB;
                    else
                        oPB.pPrevFree.pNextFree = oPB;
                    oPB.pNextFree.pPrevFree = oPB;

                    return;
                }

                while(pCur.pNextFree != null && pCur.pNextFree.cb > oPB.cb)
                    pCur = pCur.pNextFree;
                if(!object.ReferenceEquals(oPB, pCur))
                {
                    oPB.pPrevFree = pCur;
                    oPB.pNextFree = pCur.pNextFree;

                    if(oPB.pNextFree != null)
                        oPB.pNextFree.pPrevFree = oPB;
                    oPB.pPrevFree.pNextFree = oPB;

                    return;
                }

                throw new InvalidOperationException("Corruption in the BackingBuffer freelist.");
            }

            // call while BackingBuffer is locked
            public void AddToFree(PinnableBuffer oPB)
            {
                if(oPB == null || oPB.cb == 0)
                    return;

                if(oPB.pNextFree != null || oPB.pPrevFree != null)
                    throw new InvalidOperationException("Buffer double-freed.");

                if(lFree == null || lFree.cb <= oPB.cb)
                {
                    oPB.pNextFree = lFree;
                    lFree = oPB;
                    if(oPB.pNextFree != null)
                        oPB.pNextFree.pPrevFree = oPB;
                    return;
                }

                PinnableBuffer pCur = lFree;
                while(pCur.pNextFree != null && pCur.pNextFree.cb > oPB.cb)
                    pCur = pCur.pNextFree;
                oPB.pPrevFree = pCur;
                oPB.pNextFree = pCur.pNextFree;

                if(oPB.pNextFree != null)
                    oPB.pNextFree.pPrevFree = oPB;
                oPB.pPrevFree.pNextFree = oPB;
            }

            public BackingBuffer Next
            {
                get
                {
                    if(pNext != null)
                        return pNext;

                    lock(syNext)
                    {
                        if(pNext == null)
                            pNext = new BackingBuffer(this);
                    }

                    return pNext;
                }
            }


            private readonly byte[] arb;
            private GCHandle harb;
            private IntPtr parb;

            private readonly int nBuffer;
            private PinnableBuffer lFree;

            private BackingBuffer pNext;
            private readonly object syNext;
        }
    }
}
