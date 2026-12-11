using System;
using ServerTestFramework;

namespace ServerTestFramework.Utilities
{

namespace AsyncUtils
{
    // -- run a function many times in parallel (with an incrementing number supplied to each one)
    public delegate void PRFuncToCall(uint num, object obj);
    
    public class ParallelRunner
    {
        // -- main interface

        /// <summary>
        /// Starts a set of parallel function calls and waits for them to finish.
        /// Exceptions are rethrown on to caller if thrown on a thread.
        /// </summary>
        /// <param name="fToCall">the function to call</param>
        /// <param name="count">total number of calls to make (the value passed to your function is incremented each time starting from 0)</param>
        /// <param name="maxAtOnce">max number of threads to run at once</param>
        /// <param name="userData">any user-defined information to pass on (note that it is passed by referance, so all threads share the same copy)</param>
        /// <param name="threadDelay">Delay in ms between thread creations (default 0).  This is useful to prevent a ton of operations that start all at once from trying to hammer a network interface silmutaneously, which can cause packets to be dropped.</param>
        public static void Run(PRFuncToCall fToCall, uint count, uint maxAtOnce, object userData, uint threadDelay)
        {
            DoRun(fToCall, count, maxAtOnce, userData, null, threadDelay);
        }
        public static void Run(PRFuncToCall fToCall, uint count, uint maxAtOnce, object userData)
        {
            DoRun(fToCall, count, maxAtOnce, userData, null, 0);
        }

        /// <summary>
        /// Same as Run(), only returns immediately.  The returned Status object can be used to monitor the progress.
        /// If an exception occurs, it is stored in the status object.
        /// </summary>
        public static Status RunAsync(PRFuncToCall fToCall, uint count, uint maxAtOnce, object userData, uint threadDelay)
        {
            Status status=new Status(count);

            DoAsycnRun asr = new DoAsycnRun(fToCall, count, maxAtOnce, userData, status, threadDelay);
            System.Threading.Thread thread=ThreadMaker.CreateThread(asr.ThreadProc);
            thread.Start();
            return status;
        }
        public static Status RunAsync(PRFuncToCall fToCall, uint count, uint maxAtOnce, object userData)
        {
            return RunAsync(fToCall, count, maxAtOnce, userData, 0);
        }

        /// <summary>
        /// represents the status of an asynchronous run
        /// </summary>
        public class Status
        {
            //accessors
            public uint NumberFinished { get { return runsDone; } } //number of completed operations
            public uint NumberTotal { get { return runsTotal; } } //number of total operations to be done
            public bool WasError { get { return exc != null; } } //was there an error (exception) on one of the threads?
            public Exception GetError { get { return exc; } } //the exception that was thrown on a thread
            public bool IsStillRunning { get //returns true if test is still running, or if there was an error but not all threads have stopped yet
            {
                if (!WasError)
                {
                    return NumberFinished!=NumberTotal;
                }
                else
                {
                    for (uint i=0;i<threads.Length;++i)
                        if (threads[i]!=null && threads[i].IsAlive) return true;
                    return false;
                }
            }}


            //state
            internal volatile uint runsDone = 0,runsTotal = 0;
            internal volatile Exception exc = null;

            internal System.Threading.Thread []threads;

            //
            internal Status(uint total)
            {
                runsTotal = total;
            }
            internal void IncrementFinished()
            {
                lock (this)
                {
                    ++runsDone;
                }
            }
        };

        // -- internal stuff

        //perfroms the actual Run.
        private static void DoRun(PRFuncToCall fToCall, uint count, uint maxAtOnce, object sharedObj, Status status, uint threadDelay)
        {
            //...
            if (count==0 || maxAtOnce==0)
            {
                CoreGlobal.RO.Warn("ParallelRunner::DoRun - Invalid parameters provided.");
                return;
            }
            if (maxAtOnce>count) maxAtOnce=count;

            //CoreGlobal.RO.Info("ParallelRunner: Starting up to " + maxAtOnce + " threads at once to run " + count + " operations" + (status!=null?" asynchronously":"") + ", making at most 1 thread every " + threadDelay + "ms");

            //make them
            System.Threading.Thread []threads=new System.Threading.Thread[maxAtOnce];
            if (status!=null) status.threads=threads;
            ParallelRunner []pr=new ParallelRunner[maxAtOnce];

            System.Threading.AutoResetEvent are=new System.Threading.AutoResetEvent(true);

            //do them
            try
            {
                for (uint i=0; i<count; ++i)
                {
                    //find an empty thread slot
                    uint eslot=0;
                    bool foundFree=false;
                    do
                    {
                        for (uint n=0; n<maxAtOnce; ++n)
                        {
                            if (threads[n]==null)
                            {
                                eslot=n;
                                foundFree=true;
                                break;
                            }

                            if (!pr[n].isThreadAlive) //found a dead one
                            {
                                eslot=n;
                                foundFree=true;

                                if (CheckThreadException(threads,pr,status,n)) return;
                                break;
                            }
                        }
                        if (!foundFree) are.WaitOne();
                    } while (!foundFree);

                    //make another thread/runner
                    pr[eslot]=new ParallelRunner(fToCall,i,sharedObj,status,are);
                    threads[eslot]=ThreadMaker.CreateThread(pr[eslot].ThreadProc);
                    threads[eslot].Start();

                    if (threadDelay>0 && i<count-1)
                    {
                        System.Threading.Thread.Sleep((int)threadDelay);
                    }
                }

                //block until all are done
                uint numAlive;
                do
                {
                    numAlive=0;

                    for (uint i=0; i<maxAtOnce; ++i)
                    {
                        if (threads[i]!=null && pr[i].isThreadAlive) ++numAlive;

                        if (CheckThreadException(threads,pr,status,i)) return;
                    }

                    if (numAlive!=0) are.WaitOne();
                } while (numAlive!=0);
            }
            catch (System.Threading.ThreadAbortException) //if our thread is being prematurely aborted, abort all child threads too
            {
                for (uint i=0; i<maxAtOnce; ++i)
                {
                    if (threads[i]!=null)
                        threads[i].Abort();
                }

                //this type of exception is always rethrown automatically
            }

            //CoreGlobal.RO.Info("ParallelRunner: All operations done");
        }

        //checks for and deals with an exception report on a thread (will rethrow or return true to signal that the runner should end)
        private static bool CheckThreadException(System.Threading.Thread []threads, ParallelRunner []pr, Status status, uint indexToCheck)
        {
            if (pr[indexToCheck]!=null && pr[indexToCheck].wasException) //erp, was one
            {
                if (status!=null)
                    status.exc=pr[indexToCheck].exc;

                //wait on all threads to end
                //CoreGlobal.RO.Info("ParallelRunner: Waiting on all worker threads to end...");

                uint numAlive;
                do
                {
                    numAlive = 0;

                    for (uint i=0; i<threads.Length; ++i)
                    {
                        if (threads[i]!=null && threads[i].IsAlive) ++numAlive;
                    }
                    if (numAlive!=0) System.Threading.Thread.Sleep(10);
                } while (numAlive!=0);

                //throw or return that it should end
                //CoreGlobal.RO.Info("PalallelRunner: All worker threads stopped.");
                if (status!=null)
                    return true;
                else //note: stack trace will point to here rather than what the thread threw
                    throw new System.Exception("Worker thread threw an exception (see above for stack trace):\n" + pr[indexToCheck].exc.Message, pr[indexToCheck].exc);
            }
            else //all's well
                return false;
        }

        //(helper for RunAsync)
        private class DoAsycnRun
        {
            PRFuncToCall fToCallStored;
            uint countStored;
            uint maxAtOnceStored;
            object sharedObjStored;
            Status statusStored;
            uint threadDelay;

            public DoAsycnRun(PRFuncToCall fToCall, uint count, uint maxAtOnce, object sharedObj, Status status, uint threadDelayMS)
            {
                fToCallStored=fToCall;
                countStored=count;
                maxAtOnceStored=maxAtOnce;
                sharedObjStored=sharedObj;
                statusStored=status;
                threadDelay=threadDelayMS;
            }

            public void ThreadProc()
            {
                try
                {
                    //run the synchronous version
                    ParallelRunner.DoRun(fToCallStored, countStored, maxAtOnceStored, sharedObjStored, statusStored, threadDelay);
                }
                catch (System.Threading.ThreadAbortException)
                {
                    //this is normal in many cases... don't spew about it.  It will be rethrown automatically.
                }
                catch (Exception e)
                {
                    CoreGlobal.RO.Error("Caught Exception in ParallelRunner from a RunAsync call: " + e.Message);
                }
            }
        };

        //instance-specific data
        private PRFuncToCall funcToCall;
        private uint numToRun;
        private object sharedObj;

        private bool wasException;
        private Exception exc;

        Status overallStatus; //to tell it when one finishes

        System.Threading.AutoResetEvent are;
        public volatile bool isThreadAlive=true;

        //
        private ParallelRunner(PRFuncToCall ftc, uint num, object obj, Status stat, System.Threading.AutoResetEvent autoResetEvent)
        {
            funcToCall=ftc;
            numToRun=num;
            wasException=false;
            sharedObj=obj;
            overallStatus=stat;
            are=autoResetEvent;
        }

        //thread entry point
        private void ThreadProc()
        {
            try
            {
                funcToCall(numToRun, sharedObj);
                if (overallStatus!=null) overallStatus.IncrementFinished();
            }
            catch (System.Threading.ThreadAbortException)
            {
                //this is normal in many cases... don't spew about it.  It will be rethrown automatically.
            }
            catch (Exception e)
            {
                CoreGlobal.RO.Debug("Caught Exception in ParallelRunner callee(" + numToRun + "): " + e.Message+"\ncall stack of thread:\n"+e.StackTrace);
                exc=e;
                wasException=true;
            }
            finally
            {
                isThreadAlive=false;
                are.Set();
            }
        }
    };

} //namespace AsyncUtils

} //namespace ServerTestFramework.Utilities
