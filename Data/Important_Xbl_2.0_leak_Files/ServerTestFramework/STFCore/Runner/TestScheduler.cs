using System;
using System.Windows.Forms;
using System.Xml;

namespace ServerTestFramework.Runner
{
    /// <summary>
    /// Functional test schedular interface.
    /// </summary>
    public interface TestScheduler
    {
        /// <summary>
        /// Called to set up the scheduler.
        /// </summary>
        void Initialize(FunctionalSchedulerSettings schedSettings, TestEventListener listener, System.Collections.Generic.IEnumerable<TestNode> rootNodes);

        /// <summary>
        /// This call will block and run tests and block until either someone calls Stop or the tests finish.
        /// </summary>
        void Run();

        /// <summary>
        /// Stop running tests.
        /// </summary>
        void Stop();

        /// <summary>
        /// Validates that the current scheduler settings are valid.
        /// </summary>
        /// <returns>true if they are valid</returns>
        bool ValidateParameters();
    }
}
