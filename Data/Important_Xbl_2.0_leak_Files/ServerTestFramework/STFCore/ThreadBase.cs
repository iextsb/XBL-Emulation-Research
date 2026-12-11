using System;
using System.Threading;

namespace ServerTestFramework
{
    /// <summary>
    /// Utility function to just create a System.Thread (this internally updates the thread tracker automatically).
    /// (You must still call .Start() on it like normal)
    /// </summary>
    public class ThreadMaker
    {
        // -- Public

        public delegate void EmptyThreadProcDelegate();
        public delegate void ObjectThreadProcDelegate(object obj);

        //creates a thread with a proc that takes no parameters
        public static System.Threading.Thread CreateThread(EmptyThreadProcDelegate threadProc)
        {
            ThreadProc info=new ThreadProc();
            info.threadTracker = ThreadTracker.GetThreadTrackerData();
            info.isObject=false;
            info.proc=threadProc;
            return new Thread(new ThreadStart(info.Proc));
        }

        //creates a thread with a proc that takes an object as a parameter
        public static System.Threading.Thread CreateThread(ObjectThreadProcDelegate threadProc, object obj)
        {
            ThreadProc info=new ThreadProc();
            info.threadTracker = ThreadTracker.GetThreadTrackerData();
            info.isObject=true;
            info.param=obj;
            info.proc=threadProc;
            return new Thread(new ThreadStart(info.Proc));
        }
        
        // -- Internal

        //local info for the thread, and it's real proc
        private class ThreadProc
        {
            public bool isObject;
            public object proc;
            public object param;

            public object threadTracker;

            public void Proc()
            {
                ThreadTracker.SetThreadTrackerData(threadTracker);

                try
                {
                    if (isObject)
                    {
                        (proc as ObjectThreadProcDelegate)(param);
                    }
                    else
                    {
                        (proc as EmptyThreadProcDelegate)();
                    }
                }
                catch (System.Threading.ThreadAbortException) //from user calling Abort, this is ok
                {
                }
                catch (Exception e) //any other exception is not expected
                {
                    CoreGlobal.RO.Error("ThreadMaker thread crash:\n"+e);
                }
            }
        };
    };


    /// <summary>
    /// Represents a class with a worker thread (this internally updates the thread tracker automatically).
    /// </summary>
    public abstract class ThreadBase
    {
        // thread tracking object of the starting thread
        private object threadTracker;

        //implement this:
        protected abstract void ThreadBody();

        //
        public Thread TaskThread=null;

        //Starts the worker thread.  If it was already running, this request is ignored.
        public virtual void Go()
        {
            if (TaskThread==null || TaskThread.IsAlive==false)
            {
                TaskThread=new Thread(new ThreadStart(TaskThreadStarter));
                threadTracker = ThreadTracker.GetThreadTrackerData();
                TaskThread.Start();
            }
        }

        //Stops the worker thread (raises an abort exception in it)
        public virtual void Stop()
        {
            if (TaskThread != null)
                TaskThread.Abort();
            TaskThread=null;
        }

        //Blocks and waits for the thread to finish running.
        public virtual void Join()
        {
            if (TaskThread != null)
            {
                TaskThread.Join();
            }
            TaskThread=null;
        }

        //return whether the thread is still running.
        public bool IsAlive
        {
            get
            {
                if (TaskThread==null)
                    return false;
                return TaskThread.IsAlive;
            }
        }

        //used internally to call the user thread procedure
        private void TaskThreadStarter()
        {
            //set this thread's tracker data
            ThreadTracker.SetThreadTrackerData(threadTracker);

            //run it
            try
            {
                ThreadBody();
            }
            catch (System.Threading.ThreadAbortException) //from user calling Abort, this is ok
            {
            }
            catch (Exception e) //any other exception is not expected
            {
                string testName;
                ThreadTracker.GetTest(out testName);
                CoreGlobal.RO.Error("ThreadBase worker thread crash, name="+testName+":\n"+e);
            }
        }
    }
}
