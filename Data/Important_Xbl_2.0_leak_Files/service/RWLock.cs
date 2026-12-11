using System;
using System.Threading;

// Suppressing the warning for volatile being used as ref because it is in the allowed situation of being
// used for the Interlocked class.  See http://msdn.microsoft.com/en-us/library/4bw5ewxy.aspx (Compiler Warning CS0420)
#pragma warning disable 420

namespace xonline.common.service
{
    // IDisposable wrapper for RWLock
    public class RWLockHandle : IDisposable
    {
        public RWLockHandle(RWLock rwLock)
        {
            m_rwLock = rwLock;
            m_rwLock.ReadLock();
        }

        public void UpgradeToWriter()
        {
            // do we already have the write lock?
            if (IsWriter())
            {
                return;
            }

            // drop the read lock, get the write lock.  yes, this means another writer could sneak in here.
            // we have to drop the reader lock, or else there's no way for other writers to succeed.  consider the case where two
            // simultaneous readers both call upgrade.  both upgraders will be stuck waiting for the other to release the reader lock.
            m_rwLock.ReadUnlock();
            m_rwLock.WriteLock();

            // mark that we have the write lock.
            m_fWriteLock = true;
        }

        public bool IsWriter()
        {
            return m_fWriteLock;
        }

        public void Dispose()
        {
            if (m_fWriteLock)
            {
                m_rwLock.WriteUnlock();
            }
            else
            {
                m_rwLock.ReadUnlock();
            }
        }

        protected bool m_fWriteLock;
        protected RWLock m_rwLock;
    }
    
    public class RWLock
    {
        public RWLock()
        {
            m_evtWriter = new ManualResetEvent(false);
        }
        
        public void ReadLock()
        {
            // declare a new reader.
            Interlocked.Increment(ref m_cReaders);

            // check to see if a writer has annouced himself.
            while (m_fWriter)
            {
                // a pending writer exists.  remove ourselves from the reader count and block.
                Interlocked.Decrement(ref m_cReaders);
                m_evtWriter.WaitOne();

                // woke up again.  declare a new reader again and start over.
                Interlocked.Increment(ref m_cReaders);
            }
        }

        public void ReadUnlock()
        {
            // remove the reader.
            Interlocked.Decrement(ref m_cReaders);
        }

        public void WriteLock()
        {
            while (true)
            {
                // lock the write internals.
                lock (this)
                {
                    // check for an existing pending writer
                    if (!m_fWriter)
                    {
                        // none found.  we are the next writer.  set the pending flag and block the event.
                        m_fWriter = true;
                        m_evtWriter.Reset();
                        break;
                    }
                }

                // a previous writer is still active.  we have to wait and try again.
                m_evtWriter.WaitOne();
            }

            // we're scheduled to write.  wait for all the existing readers to exit.                
            while (m_cReaders > 0)
            {
                Thread.Sleep(0);
            }
        }

        public void WriteUnlock()
        {
            // lock the write internals.
            lock (this)
            {
                // clear the writer flag and wake up the event.
                m_fWriter = false;
                m_evtWriter.Set();
            }
        }

        protected volatile int m_cReaders;
        protected volatile bool m_fWriter;
        protected ManualResetEvent m_evtWriter;
    }
}
