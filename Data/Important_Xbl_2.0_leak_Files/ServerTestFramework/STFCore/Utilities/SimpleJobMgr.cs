using System;
using System.Collections;
using System.Threading;

namespace ServerTestFramework.Utilities
{
	public sealed class SimpleJobMgr
	{
		public delegate void ExecutorDelegate(ref object State);
		public class Job
		{
			public ExecutorDelegate Executor;
			public object State;
			public Exception Exception;
		}

		private Thread[] workerThreads;
        private int runningJobsCount = 0;
        private Queue pendingJobs = new Queue();
		private Queue completedJobs = new Queue();
		private AutoResetEvent completedJobEnqueued = new AutoResetEvent(false);
        private bool inProgress = false;

		public void AddJob(ExecutorDelegate executor, object state)
		{
            if (inProgress == true)
            {
                throw new Exception("SimpleJobMgr::AddJob: Cannot add job after StartJobs has been called."); 
            }
			Job newJob = new Job();
			newJob.Executor = executor;
			newJob.State = state;
			pendingJobs.Enqueue(newJob);
		}

		private void JobRunner()
		{
            while (true)
            {
                Job job;
                try
                {
                    // Get a job
                    lock(pendingJobs)
                    {
                        job = (Job)pendingJobs.Dequeue();
                        Interlocked.Increment(ref runningJobsCount);
                    }
                }
                catch(InvalidOperationException)
                {
                    // pendingJobs queue is empty; nothing left to do
                    break;
                }

                try
                {
                    // Run the job
                    job.Executor(ref job.State);
                }
                catch(Exception e)
                {
                    // Save the exception even if it's just ThreadAbortException
                    job.Exception = e;
                }
                finally
                {
                    // Store the results
                    lock(completedJobs)
                    {
                        completedJobs.Enqueue(job);
                        completedJobEnqueued.Set();
                        Interlocked.Decrement(ref runningJobsCount);
                    }
                }
            }
		}

		public void StartJobs(int numThreads)
		{
			if (numThreads < 1)
			{
				throw new ArgumentException("SimpleJobMgr::StartJobs: # of threads must be greater than 0.  numThreads == " + numThreads);
            }
            if (inProgress == true)
            {
                throw new Exception("SimpleJobMgr::StartJobs: Cannot call StartJobs twice."); 
            }
            inProgress = true;
			workerThreads = new Thread[numThreads];
			for (int i = 0; i < workerThreads.Length; i++)
			{
				workerThreads[i] = new Thread(new ThreadStart(this.JobRunner));
				workerThreads[i].Start();
			}
		}

		public void Abort()
		{
			foreach (Thread workerThread in workerThreads)
			{
				workerThread.Abort();
			}
			Join();
		}

		public void Join()
		{
			foreach (Thread workerThread in workerThreads)
			{
				workerThread.Join();
			}
		}

		public bool Empty()
		{
            lock(pendingJobs)
            {
                if (pendingJobs.Count != 0)
                {
                    return false;
                }
            }
            lock(completedJobs)
            {
                if (completedJobs.Count != 0 || Thread.VolatileRead(ref runningJobsCount) != 0)
                {
                    return false;
                }
            }
            return true;
		}

		public Job GetCompletedJob()
		{
			return GetCompletedJob(true);
		}

		public Job GetCompletedJob(bool waitForCompletedJob)
		{
            lock(this)
            {
                // Check if any pending or completed jobs still exist
                if (Empty())
                {
                    return null;
                }
                // Return a completed job immediately if possible
                lock(completedJobs)
                {
                    completedJobEnqueued.Reset();
                    if (completedJobs.Count != 0)
                    {
                        return (Job)completedJobs.Dequeue();
                    }
                }
                // Only pending jobs exist at this time
                if (waitForCompletedJob)
                {
                    completedJobEnqueued.WaitOne();
                    lock(completedJobs)
                    {
                        return (Job)completedJobs.Dequeue();
                    }
                }
                else
                {
                    return null;
                }
            }
		}
	}
}