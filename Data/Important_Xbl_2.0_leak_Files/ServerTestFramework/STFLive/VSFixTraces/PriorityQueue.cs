using System;
using System.Collections;
using System.Threading;
using STF.common.service;


namespace STF.common.utilities 
{
    public class PriorityQueue
    {
        private ArrayList _heap;
        private int _count;
        
        public PriorityQueue(int InitialSize)
        {
            _heap = new ArrayList(InitialSize);
            _count = 0;
        }

        // Inserts a new object into the priority queue
        public int Insert(IComparable obj)
        {
            int count;
            lock(this)
            {
                if (_count < _heap.Count)
                {
                    _heap[_count] = obj;
                }
                else
                {
                    _heap.Add(obj);
                }
                _count++;

                if (_count > 1)
                {
                    heapify(_count - 1);
                }
                count = _count;
            }
            return count;
        }

        // Returns the highest priority object without removing it
        // Returns null if the queue is empty
        public IComparable PeekHead()
        {
            IComparable head = null;
            lock(this)
            {
                if (_count > 0)
                {
                    head = (IComparable)_heap[0];
                }
            }
            return head;
        }

        // Removes the highest priority object and returns it
        // Returns null if the queue is empty
        public IComparable GetHead()
        {
            IComparable head = null;
            lock(this)
            {
                if (_count > 0)
                {
                    head = (IComparable)_heap[0];

                    --_count;
                    _heap[0] = _heap[_count];
                    _heap[_count] = null;
                    reheapify(0, _count);
                }
            }
            return head;
        }

        // Peek at a leaf item
        public IComparable PeekItem(int i)
        {
            IComparable item = null;
            lock(this)
            {
                if ((_count/2) < i && i < _count)
                {
                    item = (IComparable)_heap[i];
                }
            }
            return item;
        }

        // Remove a leaf item
        public IComparable GetItem(int i)
        {
            IComparable item = null;
            lock(this)
            {
                if ((_count/2) < i && i < _count)
                {
                    item = (IComparable)_heap[i];

                    --_count;
                    _heap[i] = _heap[_count];
                    _heap[_count] = null;
                    heapify(i);
                }
            }
            return item;
        }

        public int Count
        {
            get { return _count; }
        }

        private void heapify(int start)
        {
            // always gets a heap with at least 2 elements
            int c_node, p_node;       // c_node = current node, p_node = parent node
            c_node = start;           // last element in the heap
            object temp;
            
            while (c_node > 0)
            {
                p_node  = (c_node - 1)/2;  // p_node is index of parent
                if ( ((IComparable)_heap[p_node]).CompareTo(_heap[c_node]) >= 0 )
                {
                    break;
                }
                temp = _heap[p_node];
                _heap[p_node] = _heap[c_node];
                _heap[c_node] = temp;
                c_node = p_node;
            }
        }

        private void reheapify (int n, int stop)
        {
            object temp;
            int leftchild, rightchild, k;
            while (n < stop/2)
            {
                leftchild = 2 * n + 1;
                rightchild = 2 * n + 2;
                
                // handle special case of no rightchild
                if (rightchild >= stop)
                {
                    k = leftchild;
                }
                else // usual case
                {
                    if ( ((IComparable)_heap[leftchild]).CompareTo(_heap[rightchild]) > 0 )
                    {
                        k = leftchild;
                    }
                    else
                    {
                        k = rightchild;
                    }
                }

                // k now is the index of the larger of the 2 children of n
                if ( ((IComparable)_heap[n]).CompareTo(_heap[k]) >= 0 )
                {
                    break;
                }
                temp = _heap[n];
                _heap[n] = _heap[k];
                _heap[k] = temp;
                n = k;
            }
        }

        
    }

    public interface IPrioritizedTask : IComparable
    {
        TimeSpan Delay { get; }
    }
        
    public delegate void HandleTask( IPrioritizedTask task );
    public delegate object QueueExaminer( PriorityQueue queue );

    public class PrioritizedThreadPool
    {
        private PriorityQueue _queue;
        private XboxLiveThread[] _threads;
        private ManualResetEvent _tasksAvailable;
        private ManualResetEvent _noTasksLeft;
        private HandleTask _taskHandler;
        private bool _enforceDelay;
        
        public PrioritizedThreadPool(int NumberOfThreads, ThreadPriority priority, int InitialQueueSize, HandleTask TaskHandler)
        {
            _queue = new PriorityQueue( InitialQueueSize );
            _tasksAvailable = new ManualResetEvent(false);
            _noTasksLeft = new ManualResetEvent(false);
            _taskHandler = TaskHandler;
            _threads = new XboxLiveThread[ NumberOfThreads ];
            _enforceDelay = true;

            for( int i = 0; i < NumberOfThreads; i++ )
            {
                _threads[i] = new XboxLiveThread( new ThreadStart( ThreadLoop ) );
                _threads[i].Priority = priority;
                _threads[i].Start();
            }
        }

        ~PrioritizedThreadPool()
        {
            lock(this)
            {
                _noTasksLeft.Reset();
                _enforceDelay = false;
                _tasksAvailable.Set();
            }
            _noTasksLeft.WaitOne();
        }

        public object ExamineQueue( QueueExaminer examiner )
        {
            object o;
            lock(this)
            {
                o = examiner(_queue);
            }
            return o;
        }
            
        public int SubmitTask(IPrioritizedTask task)
        {
            int count;
            lock(this)
            {
                count = _queue.Insert(task);
                _tasksAvailable.Set();
            }
            return count;
        }

        public void FlushAllTasks()
        {
            lock(this)
            {
                _noTasksLeft.Reset();
                _enforceDelay = false;
                _tasksAvailable.Set();
            }
            _noTasksLeft.WaitOne();
            _enforceDelay = true;
        }
        
        public int TaskCount
        {
            get { return _queue.Count; }
        }

        private void ThreadLoop()
        {
            IPrioritizedTask nextTask;
            IPrioritizedTask processTask;
            TimeSpan delay;
            TimeSpan tempDelay;
            while (true)
            {
                try
                {
                    lock(this)
                    {
                        delay = TimeSpan.Zero;
                        nextTask = (IPrioritizedTask)_queue.PeekHead();
                        processTask = null;
                        if (nextTask == null)
                        {
                            _noTasksLeft.Set();
                            _tasksAvailable.Reset();
                        }
                        else
                        {
                            tempDelay = nextTask.Delay;
                            if (_enforceDelay && tempDelay > TimeSpan.Zero)
                            {
                                delay = tempDelay;
                                _tasksAvailable.Reset();
                            }
                            else
                            {
                                // We know we will consume the task, remove it from queue
                                processTask = (IPrioritizedTask)_queue.GetHead();
                                if (processTask != nextTask)
                                {
                                    EventBuilder.LogEvent(XEvent.Id.MC_APPLICATION_ERROR_5, "PrioritizedThreadPool processTask == nextTask assertion failed", null);
                                }
                            }
                        }
                    }

                    if (nextTask == null)
                    {
                        // no tasks available, wait until one is available
                        _tasksAvailable.WaitOne();
                    }
                    else
                    {
                        if (delay > TimeSpan.Zero)
                        {
                            // Wait until delayed task schedule time or event, whichever comes first
                            _tasksAvailable.WaitOne(delay,false);
                        }
                        else // do this task immediately
                        {
                            try
                            {
                                _taskHandler(processTask);
                            }
                            catch (Exception e)
                            {
                                EventBuilder.LogEvent(XEvent.Id.MC_APPLICATION_ERROR_6, "PrioritizedThreadPool task handler threw exception:", e);
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    EventBuilder.LogEvent(XEvent.Id.MC_APPLICATION_ERROR_7, "PrioritizedThreadPool ThreadLoop threw exception:", e);
                }
            }
        }
    }
}
