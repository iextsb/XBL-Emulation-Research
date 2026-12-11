using System;
using System.Collections;
using ServerTestFramework;

namespace ServerTestFramework.Runner
{
    /// <summary>
    /// Specific types of events that occur inside of the test scheduler.
    /// </summary>
    public enum TestAction
    {
        PreStart,   /// Test case started pre-run.
        Start,      /// Test case started running the actual test.
        PostStart,  /// Test case started post-run.
        Pause,      /// Test run paused on a node.
        Resume,     /// Test run resumed on a node.
        Pass,       /// Test returned a passed result.
        Fail,       /// Test case returned a failed result.
        Timeout,    /// Test case timed out.
        PreFail,    /// Prerun setup steps for the test failed.
        PostFail,   /// Postrun cleanup steps for the test failed.
        Retry,      /// A test case that previously failed is now being re-run.
        Ignore,     /// Test case was not completely executed (or returned not executed).
        Finish,     /// Test case completely finished.

        StartAll,   /// Tests begin running. Details will contain a count of running tests.  Node will be null for this.
        StopAll     /// Tests all fininished. Details will contain a count of all ran tests.  Node will be null for this.
    };

    /// <summary>
    /// Event arguments notifying listeners of a test result.
    /// </summary>
    [Serializable]
    public class TestEventArgs
    {
        public TestNode Node;
        public string Details;
        public TestAction Action;
        public string Message;
        public string Stack;
        public Exception Exception;
        public int BugID;
        public string BugDatabase;

        public TestEventArgs (TestNode node, string details, TestAction action)
            : this(node, details, null, action) { }

        public TestEventArgs (TestNode node, string details, System.Exception exception, TestAction action)
            : this(node, details, exception, action, 0, null) { }

        public TestEventArgs (TestNode node, string details, System.Exception exception, TestAction action, int bugID, string bugDatabase)
        {
            Node = node;
            Details = details;
            Action = action;
            if (exception != null)
            {
                Message = exception.Message;
                Stack = exception.StackTrace;
            }
            Exception = exception;
            BugID = bugID;
            BugDatabase = bugDatabase;
        }
    }

    /// <summary>
    /// This interface should be implemented by any class that would be notified by a functional test scheduler of events
    /// as it is running tests.
    /// </summary>
    public interface TestEventListener
    {
        void OnTestEvent(TestEventArgs eventArgs);
    }

    /// <summary>
    /// Allows test events to be distributed to multiple destinations.
    /// </summary>
    public class MultiTestEventListener: TestEventListener
    {
        private ArrayList _listeners = new ArrayList();

        public virtual void OnTestEvent(TestEventArgs eventArgs)
        {
            foreach (TestEventListener listener in _listeners)
            {
                listener.OnTestEvent(eventArgs);
            }
        }

        public void Add(TestEventListener listener)
        {
            _listeners.Add(listener);
        }

        public void Remove(TestEventListener listener)
        {
            _listeners.Remove(listener);
        }
    }
}
