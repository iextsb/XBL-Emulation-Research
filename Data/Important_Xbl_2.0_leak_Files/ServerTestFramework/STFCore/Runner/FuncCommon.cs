using System;
using System.Collections.Generic;
using System.Text;

using ServerTestFramework;
using ServerTestFramework.Utilities;

//This can be moved into the Runner namespace once we finish removing the back-compat classes.
namespace ServerTestFramework
{
    /// <summary>
    /// The result of a single execution of a run.
    /// These should be changed to proper case at some point.
    /// </summary>
    public enum TEST_RESULTS
    {
        NOT_EXECUTED,
        PASSED,
        FAILED
    };
}

namespace ServerTestFramework.Runner
{
    /// <summary>
    /// Information that each node needs to be used by the functional scheduler.
    /// This is reset everytime a new run is started.
    /// </summary>
    [Serializable]
    public class FunctionalSchedulerNodeData
    {
        public TEST_RESULTS RunResult = TEST_RESULTS.NOT_EXECUTED; //The result returned from running this node        
        public bool IsProcessed;            //If the scheduler has already touched the node during a run (used for parallel run code only)
        public volatile bool InProgress;    //If the scheduler is currently running the node
        public bool IsRun;                  //If the scheduler has already tried to run the node
        public bool IsPrerunning;           //If the scheduler has the node going through the prerun.
        public bool IsPostrunning;          //If the scheduler has the node going through the postrun.
        public DateTime StartTime;          //Time the run attempt for the node was started
        public DateTime EndTime;            //Time the run attempt for the node finished
        public TimeSpan TotalTime;          //Total time for all attempts this run (not counting prerun/postrun for a leaf node)
        public int NumberPassed;            //Number that passed
        public int NumberFailed;            //Number that failed
        public int NumberFailedWithBug;     //Number that failed with a bug
        public int NumberSkipped;           //Number that skipped
        public int NumberPreFailed;         //Number of prerun failures
        public int NumberPostFailed;        //Number of postrun failures
        public int NumberTimeOutFailed;     //Number of timeout failures
        public int NumberTotal;             //Total number of nodes that tried to run (may not add up to the sum of the above counts)
        //The exception returned from running this node. It doesn't need to be serialized.
        [System.Xml.Serialization.XmlIgnore]
        public Exception RunException = null;

        public FunctionalSchedulerNodeData()
        {
            Reset();
        }

        public void Reset()
        {
            IsProcessed = false;
            InProgress = false;
            IsRun = false;
            IsPrerunning = false;
            IsPostrunning = false;

            StartTime = DateTime.MinValue;
            EndTime = DateTime.MaxValue;
            TotalTime = TimeSpan.Zero;

            RunResult = TEST_RESULTS.NOT_EXECUTED;
            RunException = null;
            NumberPassed = 0;
            NumberFailed = 0;
            NumberFailedWithBug = 0;
            NumberSkipped = 0;
            NumberPreFailed = 0;
            NumberPostFailed = 0;
            NumberTimeOutFailed = 0;
            NumberTotal = 0;
        }

        public override string ToString()
        {
            return "RunResult="+RunResult+"\n"+
                   "IsProcessed="+IsProcessed+"\n"+
                   "InProgress="+InProgress+"\n"+
                   "IsRun="+IsRun+"\n"+
                   "IsPrerunning="+IsPrerunning+"\n"+
                   "StartTime="+StartTime+"\n"+
                   "EndTime="+EndTime+"\n"+
                   "TotalTime="+TotalTime+"\n"+
                   "NumberPassed="+NumberPassed+"\n"+
                   "NumberFailed="+NumberFailed+"\n"+
                   "NumberFailedWithBug="+NumberFailedWithBug+"\n"+
                   "NumberSkipped="+NumberSkipped+"\n"+
                   "NumberPreFailed="+NumberPreFailed+"\n"+
                   "NumberPostFailed="+NumberPostFailed+"\n"+
                   "NumberTimeOutFailed="+NumberTimeOutFailed+"\n"+
                   "NumberTotal="+NumberTotal+"\n"+
                   "RunException="+RunException;
        }
    }

    /// <summary>
    /// Sends events for the functional scehduler.
    /// </summary>
    public class FuncSchedulerEvents
    {
        private TestEventListener eventListener;

        public void Initialize(TestEventListener listener)
        {
            eventListener=listener;
        }

        //Called when a group is being started
        public void NodeGroupStart(TestNode node)
        {
            CoreGlobal.RO.Info("Starting Group "+node.FullName);
            eventListener.OnTestEvent(new TestEventArgs(node, "Starting a group", TestAction.Start));
        }

        //Called when a group finishes
        public void NodeGroupFinish(TestNode node)
        {
            //determine whether the anything failed in the group to see if we failed
            bool anyFailed=false;
            bool anyPassed=false;
            foreach (TestNode child in node.Children)
            {
                if (child.FunctionalData!=null)
                {
                    anyFailed=anyFailed || child.FunctionalData.SchedulerData.RunResult==TEST_RESULTS.FAILED;
                    anyPassed=anyPassed || child.FunctionalData.SchedulerData.RunResult==TEST_RESULTS.PASSED;
                }
            }

            //
            if (anyFailed)
            {
                node.FunctionalData.SchedulerData.RunResult=TEST_RESULTS.FAILED;
                CoreGlobal.RO.Error("Group "+node.FullName+" FAILED in "+(node.FunctionalData.SchedulerData.TotalTime).TotalSeconds+"s");
                eventListener.OnTestEvent(new TestEventArgs(node, "Group Failed", TestAction.Fail));
            }
            else if (anyPassed)
            {
                node.FunctionalData.SchedulerData.RunResult=TEST_RESULTS.PASSED;
                CoreGlobal.RO.Success("Group "+node.FullName+" PASSED in "+(node.FunctionalData.SchedulerData.TotalTime).TotalSeconds+"s");
                eventListener.OnTestEvent(new TestEventArgs(node, "Group Passed", TestAction.Pass));
            }
            else //in this case, a group contained tests, but none of them were able to run
            {
                node.FunctionalData.SchedulerData.RunResult=TEST_RESULTS.NOT_EXECUTED;

                CoreGlobal.RO.Warn("Group "+node.FullName+" HAD NO EXECUTION in "+(node.FunctionalData.SchedulerData.TotalTime).TotalSeconds+"s");
                eventListener.OnTestEvent(new TestEventArgs(node, "Group Had No Execution", TestAction.Fail));
            }
        }

        //Called when the whole run is starting
        public void WholeRunStarting()
        {
            eventListener.OnTestEvent(new TestEventArgs(null, "Starting run", TestAction.StartAll));
        }

        //Called when the whole run is finishing
        public void WholeRunEnding()
        {
            eventListener.OnTestEvent(new TestEventArgs(null, "Finished run", TestAction.StopAll));
        }

        //Called when the test node's PreRun is being called
        public void NodeResultPreStart(TestNode node)
        {
            CountTowardsTotal(node);

            eventListener.OnTestEvent(new TestEventArgs(node, "Pre-Running a node", TestAction.PreStart));
        }

        //Called when the test node's PostRun is being called
        public void NodeResultPostStart(TestNode node)
        {
            eventListener.OnTestEvent(new TestEventArgs(node, "Post-Running a node", TestAction.PostStart));
        }

        //Called when the test node's Run is being called
        public void NodeResultStart(TestNode node)
        {
            CoreGlobal.RO.Info("Running {0}", node.FullName);
            eventListener.OnTestEvent(new TestEventArgs(node, "Running a node", TestAction.Start));
        }

        //Called when the test run is paused while processing a node.
        public void NodePause(TestNode node)
        {
            CoreGlobal.RO.Info("Paused running on {0}", node.FullName);
            eventListener.OnTestEvent(new TestEventArgs(node, "Paused run", TestAction.Pause));
        }

        //Called when the test run is resumed after being paused while processing a node.
        public void NodeResume(TestNode node)
        {
            CoreGlobal.RO.Info("Resumed running on {0}", node.FullName);
            eventListener.OnTestEvent(new TestEventArgs(node, "Resumed run", TestAction.Resume));
        }

        //Called when a test node is being retried
        public void NodeResultRetry(TestNode node)
        {
            if (node.ChildrenCount==0)
            {
                bool hasBug = false;
                if (node.FunctionalData.SchedulerData.NumberFailedWithBug != 0)
                {
                    hasBug = true;
                }

                TestNode cur=node;
                while (cur!=null)
                {
                    System.Threading.Interlocked.Decrement(ref cur.FunctionalData.SchedulerData.NumberFailed);
                    if (hasBug)
                    {
                        System.Threading.Interlocked.Decrement(ref cur.FunctionalData.SchedulerData.NumberFailedWithBug);
                    }

                    cur=cur.Parent;
                }
            }

            CoreGlobal.RO.Info("Retrying "+node.FullName);
            eventListener.OnTestEvent(new TestEventArgs(node, "Retrying a node", TestAction.Retry));
        }

        //Fails a test node with exception details
        public void NodeResultFail(TestNode node, string reason, Exception e)
        {
            // determine if a known bug was involved
            KnownBugException kbe = e as KnownBugException;
            int bugid = 0;
            string bugdb = null;

            if (kbe != null)
            {
                bugid = kbe.BugID;
                bugdb = kbe.BugDatabase;
            }
            else if (node.FunctionalData.BugID != 0)
            {
                bugid = node.FunctionalData.BugID;
                bugdb = node.FunctionalData.BugDatabase;
                CoreGlobal.RO.Warn(node.FullName+" has failed with a non-KnownBugException and the BugID field set.  Please update this test to throw a KnownBugException if this is actually a known bug.");
            }

            // update results throughout the tree
            if (node.ChildrenCount==0)
            {
                TestNode cur=node;
                while (cur!=null)
                {
                    System.Threading.Interlocked.Increment(ref cur.FunctionalData.SchedulerData.NumberFailed);
                    if (bugid != 0)
                    {
                        System.Threading.Interlocked.Increment(ref cur.FunctionalData.SchedulerData.NumberFailedWithBug);
                    }

                    cur=cur.Parent;
                }
            }

            node.FunctionalData.SchedulerData.RunResult=TEST_RESULTS.FAILED;
            if (reason!=null && reason.Length>0)
            {
                CoreGlobal.RO.Error(reason+(e!=null?"\n"+e:""));
            }
            CoreGlobal.RO.Error(node.FullName+" FAILED in "+(node.FunctionalData.SchedulerData.EndTime-node.FunctionalData.SchedulerData.StartTime).TotalSeconds+"s");

            eventListener.OnTestEvent(new TestEventArgs(node, reason, e, TestAction.Fail, bugid, bugdb));
        }

        //Passes a test node
        public void NodeResultPass(TestNode node)
        {
            if (node.ChildrenCount==0)
            {
                TestNode cur=node;
                while (cur!=null)
                {
                    System.Threading.Interlocked.Increment(ref cur.FunctionalData.SchedulerData.NumberPassed);

                    cur=cur.Parent;
                }
            }

            node.FunctionalData.SchedulerData.RunResult=TEST_RESULTS.PASSED;
            CoreGlobal.RO.Success(node.FullName+" PASSED in "+(node.FunctionalData.SchedulerData.EndTime-node.FunctionalData.SchedulerData.StartTime).TotalSeconds+"s");
            eventListener.OnTestEvent(new TestEventArgs(node, "", TestAction.Pass));
        }

        //Test node time out
        public void NodeResultTimeOut(TestNode node)
        {
            TestNode cur = node;
            while (cur != null)
            {
                System.Threading.Interlocked.Increment(ref cur.FunctionalData.SchedulerData.NumberTimeOutFailed);

                cur = cur.Parent;
            }

            node.FunctionalData.SchedulerData.RunResult = TEST_RESULTS.FAILED;
            CoreGlobal.RO.Error(node.FullName + " exceeded execution timeout period.");
            eventListener.OnTestEvent(new TestEventArgs(node, "Timed Out", TestAction.Timeout));
        }

        //A test node was skipped, either by an ignore attribute or because it returned that it didn't run
        public void NodeResultSkip(TestNode node, string reason)
        {
            if (node.FunctionalData==null || !node.FunctionalData.SchedulerData.IsProcessed)
                return;

            UncountTowardsTotal(node);

            if (node.ChildrenCount==0)
            {
                TestNode cur=node;
                while (cur!=null)
                {
                    System.Threading.Interlocked.Increment(ref cur.FunctionalData.SchedulerData.NumberSkipped);

                    cur=cur.Parent;
                }
            }

            node.FunctionalData.SchedulerData.RunResult = TEST_RESULTS.NOT_EXECUTED;

            CoreGlobal.RO.Info(String.Format("{0} SKIPPED({1}) in {2}s", node.FullName, reason, (node.FunctionalData.SchedulerData.EndTime-node.FunctionalData.SchedulerData.StartTime).TotalSeconds));
            eventListener.OnTestEvent(new TestEventArgs(node, String.Format(reason), TestAction.Ignore));

            //mark all children as skipped as well
            foreach (TestNode child in node.Children)
                NodeResultSkip(child, reason);
        }

        //Indicates that a PreRun failed on a node (or a dependency was not met, in which case this is called without a preceding PreRun start event)
        public void NodePreRunFailed(TestNode node, string reason, System.Exception e, bool outputMessage)
        {
            CountTowardsTotal(node);

            TestNode cur=node;
            while (cur!=null)
            {
                System.Threading.Interlocked.Increment(ref cur.FunctionalData.SchedulerData.NumberPreFailed);

                cur=cur.Parent;
            }

            if (outputMessage)
            {
                CoreGlobal.RO.Error(reason+(e!=null?"\n"+e:""));
            }

            node.FunctionalData.SchedulerData.RunResult=TEST_RESULTS.FAILED;
            if (e!=null)
            {
                eventListener.OnTestEvent(new TestEventArgs(node, reason, e, TestAction.PreFail));
            }
            else
            {
                eventListener.OnTestEvent(new TestEventArgs(node, reason, TestAction.PreFail));
            }
        }

        //Indicates that a PostRun failed on a node
        public void NodePostRunFailed(TestNode node, string reason, System.Exception e)
        {
            CountTowardsTotal(node); //normally way may not have counted a node that returned not executed... however, it postrun fails we will count it anyways, since something is wrong

            TestNode cur=node;
            while (cur!=null)
            {
                System.Threading.Interlocked.Increment(ref cur.FunctionalData.SchedulerData.NumberPostFailed);

                cur=cur.Parent;
            }

            eventListener.OnTestEvent(new TestEventArgs(node, reason, e, TestAction.PostFail));
        }

        //Called when the test run has completely finished processing a node.
        public void NodeFinish(TestNode node)
        {
            eventListener.OnTestEvent(new TestEventArgs(node, "Node finished", TestAction.Finish));
        }

        //causes a node to be counted as part of the total
        private void CountTowardsTotal(TestNode node)
        {
            if (node.ChildrenCount==0 && node.FunctionalData.SchedulerData.NumberTotal==0)
            {
                TestNode cur=node;
                while (cur!=null)
                {
                    System.Threading.Interlocked.Increment(ref cur.FunctionalData.SchedulerData.NumberTotal);

                    cur=cur.Parent;
                }
            }
        }

        //if a node is counted towards the total right now, remove that count
        private void UncountTowardsTotal(TestNode node)
        {
            if (node.ChildrenCount==0 && node.FunctionalData.SchedulerData.NumberTotal==1)
            {
                TestNode cur=node;
                while (cur!=null)
                {
                    System.Threading.Interlocked.Decrement(ref cur.FunctionalData.SchedulerData.NumberTotal);

                    cur=cur.Parent;
                }
            }
        }
    }

    /// <summary>
    /// Misc helpers for the functional scheduler.
    /// </summary>
    public class FuncSchedulerHelpers
    {
        //Prints out a summary of the run
        public static void PrintRunSummary(TestNode root, int indentLevel)
        {
            if (root.ChildrenCount==0 || root.FunctionalData==null || root.FunctionalData.SchedulerData==null || root.FunctionalData.SchedulerData.RunResult==TEST_RESULTS.NOT_EXECUTED)
            {
                return;
            }

            //print us
            string prefix="";
            for (int i=0; i<indentLevel; ++i)
            {
                prefix+="  ";
            }

            string text=prefix+root.Name;
            text+=" - Passed: "+root.FunctionalData.SchedulerData.NumberPassed+"/"+root.FunctionalData.SchedulerData.NumberTotal;
            if (root.FunctionalData.SchedulerData.NumberTotal>0)
            {
                text+=" ("+(int)((100.0f*root.FunctionalData.SchedulerData.NumberPassed/root.FunctionalData.SchedulerData.NumberTotal))+"%)";
            }

            if (root.FunctionalData.SchedulerData.NumberFailed>0)
            {
                text+=",  Failed: " + root.FunctionalData.SchedulerData.NumberFailed + "/" + root.FunctionalData.SchedulerData.NumberTotal;

                if (root.FunctionalData.SchedulerData.NumberFailedWithBug > 0)
                {
                    text += " (Bugs: " + root.FunctionalData.SchedulerData.NumberFailedWithBug + ")";
                }
            }

            if (root.FunctionalData.SchedulerData.NumberPreFailed>0)
            {
                text+=",  PreFailed: " + root.FunctionalData.SchedulerData.NumberPreFailed;
            }

            if (root.FunctionalData.SchedulerData.NumberPostFailed>0)
            {
                text+=",  PostFailed: " + root.FunctionalData.SchedulerData.NumberPostFailed;
            }

            if (root.FunctionalData.SchedulerData.NumberSkipped>0)
            {
                text+=",  Skipped: " + root.FunctionalData.SchedulerData.NumberSkipped;
            }

            if (root.FunctionalData.SchedulerData.NumberTimeOutFailed > 0)
            {
                text += ",  Timed out: " + root.FunctionalData.SchedulerData.NumberTimeOutFailed + "/" + root.FunctionalData.SchedulerData.NumberTotal;
            }

            text+=",  Time: "+root.FunctionalData.SchedulerData.TotalTime.TotalSeconds+"s";

            if (root.FunctionalData.SchedulerData.RunResult==TEST_RESULTS.FAILED)
            {
                CoreGlobal.RO.Error(text);
            }
            else if (root.FunctionalData.SchedulerData.RunResult==TEST_RESULTS.PASSED)
            {
                CoreGlobal.RO.Success(text);
            }
            else
            {
                CoreGlobal.RO.Warn(text);
            }

            //print children
            foreach (TestNode child in root.Children)
            {
                PrintRunSummary(child, indentLevel+1);
            }
        }
    }
}
