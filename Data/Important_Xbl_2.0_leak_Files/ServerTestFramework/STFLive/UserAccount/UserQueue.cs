using System;
using System.Collections;
using System.Threading;

using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.Database;

using System.Diagnostics;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class UserQueue
    {
        // this class contains a queue of available SimpleUser objects
        private ulong m_basePuid;
        private int m_count;
        private string m_prefix;
        private Queue m_userQueue;

        public string Prefix { get { return m_prefix; } }

        public UserQueue(ulong basePuid, int count, string prefix)
        {
            m_basePuid = basePuid;
            m_count = count;
            m_prefix = prefix;
            m_userQueue = new Queue(count);

            for (int i = 0; i < m_count; i++)
            {
                m_userQueue.Enqueue((ulong)(basePuid + (ulong)i));
            }
        }

        public ulong InterlockedGetUser()
        {
            ulong userPuid = 0;
            bool success = false;

            while (!success)
            {
                while (m_userQueue.Count == 0) Thread.Sleep(5);
                lock (m_userQueue)
                {
                    // we need to do an extra check here just to ensure that nothing changed before the lock
                    if (m_userQueue.Count > 0)
                    {
                        userPuid = (ulong)m_userQueue.Dequeue();
                        success = true;
                    }
                }
            }

            return userPuid;
        }

        public void InterlockedQueueUser(ulong userPuid)
        {
            lock (m_userQueue)
            {
                m_userQueue.Enqueue(userPuid);
            }
        }
    }


    public class QueuedUser
    {
        protected UserQueue m_userQueue;
        protected ulong m_userPuid;

        public QueuedUser()
        {
            m_userPuid = 0;
            m_userQueue = null;
        }

        // this method is called in the destructor. It needs to revert the user
        // back to the original state.
        public virtual void RevertUser()
        {
            throw new Exception("A RevertUser() method must be implemented for the derived class");
        }

        protected void InitializeFromQueue(UserQueue queue)
        {
            Debug.Assert(queue != null);
            m_userQueue = queue;
            m_userPuid = queue.InterlockedGetUser();
        }

        protected void RequeueUser()
        {
            if (m_userQueue != null && m_userPuid != 0)
            {
                m_userQueue.InterlockedQueueUser(m_userPuid);
                m_userPuid = 0;
                m_userQueue = null;
            }
        }

        public ulong UserPuid
        {
            get { return m_userPuid; }
        }

        ~QueuedUser()
        {
            if (m_userQueue != null && m_userPuid != 0)
            {
                RequeueUser();
            }
        }
    }

    public class SimpleStressUser : QueuedUser, IDisposable
    {
        public SimpleStressUser(UserQueue queue)
        {
            InitializeFromQueue(queue);
        }

        public override void RevertUser()
        {
            RequeueUser();
        }

        public void Dispose()
        {
            RevertUser();
        }
    }

}

