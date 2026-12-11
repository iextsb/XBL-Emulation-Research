using System;
using System.IO;
using System.Threading;
using System.Collections.Generic;
using System.Text;
using System.Xml.Serialization;

using ServerTestFramework;
using ServerTestFramework.Utilities.AsyncUtils;
using ServerTestFramework.Utilities;
using ServerTestFramework.Core.Utilities;


namespace ServerTestFramework.Runner
{
    /// <summary>
    /// Overall parameters to the functional scheduler.
    /// </summary>
    public class FunctionalSchedulerSettings
    {
        public int    TimesToTryRun   = 1;             //The number of times to try prerun, run, and postrun (for purposes of retrying failures).
        public bool   AllowAsync      = true;          //Allow nodes to run in parallel if they are marked for it.
        public bool   RunLooped       = false;         //Run tests in a loop until told to stop.
        public bool   DryRun          = false;         //If true, the scheduler is run normally (including generating events), but no Run/PreRun/PostRun methods are actually called on the tests, and everything returns passed.
        public bool   SkipPreRun      = false;         //If true, PreRun will not be called and no events will be generated for PreRun
        public bool   SkipPostRun     = false;         //If true, PostRun will not be called and no events will be generated for PostRun
    }

    /// <summary>
    /// The functional scheduler.
    /// </summary>
    public class FuncScheduler: TestScheduler
    {
        //Stored data we need
        FuncSchedulerEvents EventSender=new FuncSchedulerEvents();
        IEnumerable<TestNode> roots;
        FunctionalSchedulerSettings settings;
        MemoryReportDestination rootLogDestination;

        bool isStopping=false;
        volatile bool isRunning=false;
        volatile Thread runnerThread=null;
        object runnerThreadLock=new object();
        Dictionary<string, Dictionary<string, bool>> NodePrerequisitesDatas=null;
        bool isPaused=false;
        ManualResetEvent pauseBlocker=new ManualResetEvent(true);


        #region Scheduler Interface Implementation

        //Set up the scheduler.
        public void Initialize(FunctionalSchedulerSettings schedSettings, TestEventListener listener, IEnumerable<TestNode> rootNodes)
        {
            //store important parts
            roots=rootNodes;
            settings=schedSettings;

            //set up event listener
            if (listener==null)
            {
                listener=new MultiTestEventListener();
            }

            EventSender.Initialize(listener);
        }

        //Run the tests and block until either someone calls Stop or the tests finish.
        public void Run()
        {
            if (!settings.RunLooped && !settings.DryRun)
            {
                rootLogDestination = new MemoryReportDestination();
                Report.GetRoot().AddReportDestination(rootLogDestination);
            }

            isStopping=false;
            isRunning=true;
            Resume(); //clear out any stray paused state

            try
            {
                //clean it up for each new run.
                if (NodePrerequisitesDatas != null)
                {
                    NodePrerequisitesDatas.Clear();
                }

                //do run
                do
                {
                    ResetNodeData(roots);
                    EventSender.WholeRunStarting();

                    DateTime startTime=DateTime.Now;
                    bool aborted=false;
                    try
                    {
                        runnerThread=Thread.CurrentThread;

                        try
                        {
                            RunNodeList(roots);
                            CoreGlobal.RO.Info("");
                        }
                        catch (ThreadAbortException)
                        {
                            aborted=true;
                            Thread.ResetAbort();
                        }
                        catch (Exception runExc)
                        {
                            CoreGlobal.RO.Fatal("Unexpected exception in functional scheduler: "+runExc);
                            isStopping=true;
                        }
                    }
                    finally
                    {
                        //lock (runnerThreadLock)
                        {
                            runnerThread=null;
                        }
                    }

                    DateTime endTime=DateTime.Now;
                    EventSender.WholeRunEnding();

                    //print results
                    if (isStopping)
                    {
                        aborted=true;
                    }

                    CoreGlobal.RO.Info("Functional Run "+(aborted?"aborted after":"completed in")+" "+(endTime-startTime).TotalSeconds+"s");
                    foreach (TestNode root in roots)
                    {
                        FuncSchedulerHelpers.PrintRunSummary(root, 0);
                    }
                    if (!settings.RunLooped && !settings.DryRun)
                        SerializeRun();
                } while (settings.RunLooped && !isStopping);
            }
            catch (Exception fre)
            {
                CoreGlobal.RO.Error("Unexpected exception in functional runner: "+fre);
            }
            finally
            {
                isRunning=false;

                Report root = Report.GetRoot();

                root.BlockUntilQueuedLinesAreProcessed();

                if (root.ContainsReportDestination(rootLogDestination))
                    root.RemoveReportDestination(rootLogDestination);
            }
        }

        //Pause running tests.
        public void Pause()
        {
            if (isPaused || !isRunning)
            {
                return;
            }

            isPaused=true;
            pauseBlocker.Reset();
        }

        //Resume running tests if paused.
        public void Resume()
        {
            isPaused=false;
            pauseBlocker.Set();
        }

        //Abort running tests.
        public void Stop()
        {
            isStopping=true;

            Resume(); //need to unpause if we are paused so the manual reset event unblocks so that thread abort can be processed.

            if (runnerThread!=null && isRunning)
            {
                //lock (runnerThreadLock)
                {
                    if (runnerThread!=null && isRunning)
                    {
                        runnerThread.Abort();
                    }
                }
            }

            while (isRunning)
            {
                //TODO: using a blocking object so Run can signal us when done
                System.Threading.Thread.Sleep(50);
            }
        }

        public bool IsPaused()
        {
            return isPaused;
        }

        //Validates that the current scheduler settings are valid.
        public bool ValidateParameters()
        {
            if (roots==null || settings==null)
                return false;
            else
                return true;
        }

        #endregion //Scheduler Interface Implementation

        #region Running Code

        //Prepares a tree to be used by the functional scheduler by initializing all node-specific data
        private void ResetNodeData(IEnumerable<TestNode> nodes)
        {
            foreach (TestNode node in nodes)
            {
                if (node.FunctionalData!=null)
                {
                    node.FunctionalData.SchedulerData=new FunctionalSchedulerNodeData();

                    ResetNodeData(node.Children);
                }
            }
        }

        private void WaitForPause(TestNode node)
        {
            if (isPaused)
            {
                EventSender.NodePause(node);
                pauseBlocker.WaitOne();
                EventSender.NodeResume(node);
            }
        }

        //Processes a single node, including pre/post setup.
        private void RunNode(TestNode node)
        {
            if (isStopping)
            {
                return;
            }

            //we only care about functional nodes
            if (node.FunctionalData==null)
            {
                return;
            }

            //check if this node is elligable to be run
            if (!node.FunctionalData.Enabled || node.FunctionalData.SchedulerData.IsRun) //if not enabled or already run
            {
                return;
            }

            node.FunctionalData.SchedulerData.IsRun=true;
            node.FunctionalData.SchedulerData.IsProcessed=true; //we're processing it now

            if (node.FunctionalData.Ignored) //ignored
            {
                EventSender.NodeResultSkip(node, "The node is marked as Ignored");
                return;
            }

            //run it
            node.FunctionalData.SchedulerData.InProgress=true;
            ThreadTracker.Reset();
            ThreadTracker.SetTest(node.FullName); //set this test name to this thread

            WaitForPause(node);

            try
            {
                //make sure all dependencies run first
                if (node.FunctionalData.Dependencies.Count>0)
                {
                    foreach (string dependantName in node.FunctionalData.Dependencies)
                    {
                        //find the node we are dependant on
                        TestNode dependantNode=null;
                        if (!dependantName.Contains(".")) //refers to a sibling
                        {
                            if (node.Parent!=null)
                            {
                                dependantNode=TestNode.FindNode(node.Parent, node.Parent.Name+"."+dependantName);
                            }
                        }
                        else //fully qualitfied name
                        {
                            foreach (TestNode treeRoots in roots)
                            {
                                dependantNode=TestNode.FindNode(treeRoots, dependantName);
                                if (dependantNode!=null) break;
                            }
                        }

                        if (dependantNode==null)
                        {
                            EventSender.NodePreRunFailed(node, node.FullName+" cannot run because it depends on a node that does not exist: "+dependantName, null, true);
                            return;
                        }

                        if (dependantNode.FunctionalData==null)
                        {
                            EventSender.NodePreRunFailed(node, node.FullName+" cannot run because it depends on a node that is not a functional node: "+dependantName, null, true);
                            return;
                        }

                        //now run the dependant node
                        if (!dependantNode.FunctionalData.Enabled)
                        {
                            dependantNode.FunctionalData.Enabled=true;
                        }
                        RunNode(dependantNode);

                        ThreadTracker.Reset();
                        ThreadTracker.SetTest(node.FullName); //set this test name back to this thread, since running the other node probably changed it

                        do //TODO: use a blocking object here to wait instead of this
                        {
                            System.Threading.Thread.Sleep(10);
                        } while (dependantNode.FunctionalData.SchedulerData.InProgress);

                        if (dependantNode.FunctionalData.SchedulerData.RunResult==TEST_RESULTS.FAILED)
                        {
                            EventSender.NodePreRunFailed(node, node.FullName+" cannot run because a dependent node failed: "+dependantName, null, true);
                            return;
                        }

                        if (dependantNode.FunctionalData.SchedulerData.RunResult==TEST_RESULTS.NOT_EXECUTED)
                        {
                            EventSender.NodePreRunFailed(node, node.FullName+" cannot run because a dependent node was not run: "+dependantName, null, true);
                            return;
                        }
                    }
                }

                //now do the actual node
                try
                {
                    System.Exception prerunException=null;
                    if (!settings.SkipPreRun)
                    {
                        node.FunctionalData.SchedulerData.IsPrerunning=true;
                        EventSender.NodeResultPreStart(node);
                        prerunException=TryNodePreRun(node);
                        node.FunctionalData.SchedulerData.IsPrerunning=false;
                    }

                    if (prerunException==null)
                    {
                        //if the node has children, we need to run those instead, else we just run the node
                        if (node.ChildrenCount>0)
                        {
                            RunNodeList(node.Children);
                        }
                        else
                        {
                            RunNodeSingle(node);
                        }
                    }
                    else //prerun failed
                    {
                        if (prerunException is DidNotExecuteException)
                        {
                            EventSender.NodeResultSkip(node, prerunException.Message);
                        }
                        else
                        {
                            EventSender.NodePreRunFailed(node, "PreRun (Prerequisites) failed.", prerunException, false);
                        }
                    }
                }
                finally
                {
                    node.FunctionalData.SchedulerData.IsPrerunning=false;

                    if (!settings.SkipPostRun)
                    {
                        try
                        {
                            node.FunctionalData.SchedulerData.IsPostrunning=true;
                            EventSender.NodeResultPostStart(node);
                            System.Exception postrunException=TryNodePostRun(node);
                            node.FunctionalData.SchedulerData.IsPostrunning=false;
                            if (postrunException != null)
                            {
                                if (postrunException is DidNotExecuteException)
                                {
                                    EventSender.NodeResultSkip(node, postrunException.Message);
                                }
                                else
                                {
                                    EventSender.NodePostRunFailed(node, "PostRun (Cleanup) failed.", postrunException);
                                }
                            }
                        }
                        finally
                        {
                            node.FunctionalData.SchedulerData.IsPostrunning=false;
                        }
                    }
                }
            }
            finally
            {
                node.FunctionalData.SchedulerData.InProgress=false;
                EventSender.NodeFinish(node);

                ThreadTracker.Reset();

                // set thread's test name to parent
                if (node.Parent!=null)
                {
                    ThreadTracker.SetTest(node.Parent.FullName);
                }
            }
        }

        /// <summary>
        /// Returns a serializable dictionary which contains the contents of the functional
        /// scheduler node data of a subtree which is passed in.
        /// </summary>
        /// <param name="rootNode"></param>
        /// <returns></returns>
        private SerializableDictionary<string, FunctionalSchedulerNodeData> GetSerializableFunctionalData(TestNode rootNode)
        {
            if (rootNode == null)
                return null;

            List<TestNode> nodes = new List<TestNode>();
            rootNode.GetFlattenedSubtree(ref nodes);
            SerializableDictionary<string, FunctionalSchedulerNodeData> data = new SerializableDictionary<string, FunctionalSchedulerNodeData>();
            foreach (TestNode node in nodes)
            {
                if (node.FunctionalData != null)
                {
                    FunctionalSchedulerNodeData nd = node.FunctionalData.SchedulerData;
                    if (nd != null && nd.IsRun)
                        data.Add(node.FullName, nd);
                }
            }

            return data;
        }

        /// <summary>
        /// Takes the first node's name (for convenience and assuming that most runs are a single-dll)
        /// and serializes the current run's results to a file in the format 
        /// SuiteNameSerializedRunResultsTimestamp.xml. Saves into the FuncOutput\SerializedRunResults path.
        /// </summary>
        public void SerializeRun()
        {
            string path = null;
            try
            {
                IEnumerator<TestNode> localRoots = roots.GetEnumerator();
                localRoots.MoveNext();

                string name = String.Empty;
                if (localRoots.Current != null)
                {
                    TestNode last;
                    do
                    {
                        name += localRoots.Current.Name;
                        last = localRoots.Current;
                        localRoots.MoveNext();
                    }
                    while (localRoots.Current != last);

                    name = name.Substring(0, (name.Length > 100) ? 100 : name.Length); //El Truncate-o.

                    string timeStamp = DateTime.Now.ToString("MMddyyyyHHmmss");

                    path = String.Format("FuncOutput\\SerializedRunResults\\{0}{1}.serializedresult_xml", name, timeStamp);                    
                }
            }
            catch (Exception ex)
            {
                CoreGlobal.RO.Warn("Error while setting up the file to serialize the test run. This can be ignored for testing purposes but probably indicates a bug in STF.");
                CoreGlobal.RO.Warn(ex.Message);
                CoreGlobal.RO.Warn(ex.StackTrace);
            }
            if (!String.IsNullOrEmpty(path))
                SerializeRun(path);
        }

        /// <summary>
        /// Takes the root loglines and the test case functional scheduler node data and serializes them into a file.        
        /// </summary>
        /// <param name="path"></param>
        public void SerializeRun(string path)
        {
            FileStream resultsStream = null;
            try
            {
                if (!Directory.Exists("FuncOutput\\SerializedRunResults"))
                    Directory.CreateDirectory("FuncOutput\\SerializedRunResults");
                resultsStream = File.Create(path);

                SerializedRunResults results = new SerializedRunResults();
                List<SerializableDictionary<string, FunctionalSchedulerNodeData>> data = new List<SerializableDictionary<string, FunctionalSchedulerNodeData>>();
                foreach (TestNode node in roots)
                {
                    data.Add(GetSerializableFunctionalData(node));
                }

                results.SchedulerData = data;
                results.LogLines = rootLogDestination.LogLines;

                XmlSerializer serializer = new XmlSerializer(typeof(SerializedRunResults));
                serializer.Serialize(resultsStream, results);
            }
            catch (Exception ex)
            {
                CoreGlobal.RO.Warn("Error while serializing the test case run. This can be ignored for testing purposes but probably indicates a bug in STF.");
                CoreGlobal.RO.Warn(ex.Message);
                CoreGlobal.RO.Warn(ex.StackTrace);   
            }
            finally
            {
                try { resultsStream.Close(); } catch (Exception) { }//*GULP*. Don't want to risk it.
            }
        }

        /// <summary>
        /// Collect Prerequisites Data.
        /// </summary>
        private void CollectNodePrerequisitesData(TestNode root)
        {
            CollectNodePrerequisitesDataRecurse(root.Children);
        }

        /// <summary>
        /// Traverse the nodes tree to populate NodePrerequisitesData.
        /// </summary>
        /// <param name="nodes"></param>
        private void CollectNodePrerequisitesDataRecurse(System.Collections.Generic.IEnumerable<TestNode> nodes)
        {
            foreach (TestNode node in nodes)
            {
                if (node.FunctionalData != null)
                {
                    if (node.ChildrenCount > 0) //group node
                    {
                        CollectNodePrerequisitesDataRecurse(node.Children);
                    }
                    else //leaf node
                    {
                        //check if this node is elligable to be run
                        //if not enabled or already run or ignored, skip
                        if (!node.FunctionalData.Enabled
                            || node.FunctionalData.SchedulerData.IsRun
                            || node.FunctionalData.Ignored)
                        {
                            continue;
                        }

                        NodeTaggingData.ValueSet nodeReqs = node.TaggingData.GetAllTrunkValues("Prerequisite");


                        if (nodeReqs.Count > 0)
                        {
                            foreach (NodeTaggingData.Value myReq in nodeReqs)
                            {
                                string key = myReq.ToString().ToLower();
                                if (!NodePrerequisitesDatas[node.ContainingDll].ContainsKey(key))
                                {
                                    //Initalize the value to be true so that by default all the envrequirements are met.
                                    NodePrerequisitesDatas[node.ContainingDll].Add(key, true);
                                }
                            }
                        }
                    }
                }
            }
        }

        //Attempts to run the setup steps for a node.  Returns null on success, else returns the exception that was thrown.
        private System.Exception TryNodePreRun(TestNode node)
        {
            System.Exception exception=null;
            int tryCount=(node.FunctionalData.AllowRetries?settings.TimesToTryRun:1);
            for (int retry=0; retry<tryCount; ++retry)
            {
                if (retry>0)
                {
                    CoreGlobal.RO.Info("Retrying PreRun.");
                }

                WaitForPause(node);

                try
                {
                    if (!settings.DryRun)
                    {
                        if (node.Parent == null)
                        {
                            lock (runnerThreadLock)
                            {
                                if (NodePrerequisitesDatas == null)
                                    NodePrerequisitesDatas = new Dictionary<string, Dictionary<string, bool>>();
                                if (!NodePrerequisitesDatas.ContainsKey(node.ContainingDll))
                                {
                                    NodePrerequisitesDatas.Add(node.ContainingDll, new Dictionary<string, bool>());
                                }
                                Dictionary<string, bool> NodePrerequisitesData = NodePrerequisitesDatas[node.ContainingDll];
                                NodePrerequisitesData.Clear();

                                // We do the Prerequisite at suite level in order to
                                // - avoid duplicate check
                                // - find out what is missing as soon as possible
                                CollectNodePrerequisitesData(node);
                                // Leave the actual Prerequisite check to each of the suite
                                // so, each of the suite can decide what I want to check.
                                if (!node.Prerequisites(ref NodePrerequisitesData))
                                {
                                    CoreGlobal.RO.Warn("Prerequisites Check for suite " + node.ContainingDll + " failed. Some of tests may fail.");
                                }
                            }
                        }
                        else
                        {
                            // We will check prerequisites flag at testcases/testgroup level and see if it is being met.
                            // If not, skip node run.
                            NodeTaggingData.ValueSet nodeReqs = node.TaggingData.GetAllTrunkValues("Prerequisite");

                            foreach (NodeTaggingData.Value myReq in nodeReqs)
                            {
                                string key = myReq.ToString().ToLower();

                                if (NodePrerequisitesDatas[node.ContainingDll].ContainsKey(key))
                                {
                                    if (!NodePrerequisitesDatas[node.ContainingDll][key])
                                    {
                                        throw new TestSuiteException("Prerequisites Check failed. Skip the node. Please check the status: " + key + ".");
                                    }
                                }
                                else
                                {
                                    //We shouldn't be here
                                    throw new StfException(key + " was not found in NodePrerequisitesData. What's up?");
                                }
                            }
                        }
                        node.Scheduler_DoPreRun(RUN_TYPE.FUNCTIONAL);
                    }
                    return null;
                }
                catch (ThreadAbortException)
                {
                    EventSender.NodeResultSkip(node, "The run was aborted"); //mark it as skipped if it was interrupted
                }
                catch (Exception e)
                {
                    CoreGlobal.RO.Error("PreRun (Prerequisites) failed on "+node.FullName+": "+e);
                    exception=e;
                }
            }

            return exception;
        }

        //Attempts to run the cleanup steps for a node.  Returns null on success, else returns the exception that was thrown.
        private System.Exception TryNodePostRun(TestNode node)
        {
            System.Exception exception=null;
            int tryCount=(node.FunctionalData.AllowRetries?settings.TimesToTryRun:1);
            for (int retry=0; retry<tryCount; ++retry)
            {
                if (retry>0)
                {
                    CoreGlobal.RO.Info("Retrying PostRun.");
                }

                WaitForPause(node);

                try
                {
                    if (!settings.DryRun)
                    {
                        node.Scheduler_DoPostRun(RUN_TYPE.FUNCTIONAL);
                    }
                    return null;
                }
                catch (Exception e)
                {
                    CoreGlobal.RO.Warn("Node PostRun failed on "+node.FullName+": "+e);
                    exception=e;
                }
            }

            return exception;
        }
        //Thread to run a single node
        private static void RunNodeSingle_ThreadProc(object data)
        {
            TestNode node=(TestNode)data;
            node.FunctionalData.SchedulerData.RunException=null;
            try
            {
                node.Run(RUN_TYPE.FUNCTIONAL);
            }
            catch (Exception e)
            {
                node.FunctionalData.SchedulerData.RunException=e;
            }
        }

        //Runs the contents (not pre/post) of an actual test node
        private void RunNodeSingle(TestNode node)
        {
            EventSender.NodeResultStart(node);

            int tryCount=(node.FunctionalData.AllowRetries?settings.TimesToTryRun:1);
            int timeOut=node.FunctionalData.Timeout;
            for (int retry=0; retry<tryCount; ++retry)
            {
                if (retry>0)
                {
                    EventSender.NodeResultRetry(node);
                }

                WaitForPause(node);

                //run it
                Exception runException=null;
                bool isTimeOut=false;
                try
                {
                    Thread runNodeSingleThread=null;
                    try
                    {
                        node.FunctionalData.SchedulerData.StartTime=DateTime.Now;
                        if (!settings.DryRun)
                        {
                            runNodeSingleThread = ThreadMaker.CreateThread(RunNodeSingle_ThreadProc, (object)node);
                            runNodeSingleThread.IsBackground=true;
                            runNodeSingleThread.Start();
                            runNodeSingleThread.Join(timeOut);

                            if (runNodeSingleThread.IsAlive)
                            {
                                isTimeOut = true;
                            }
                            else
                            {
                                runException=node.FunctionalData.SchedulerData.RunException;
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        runException=new DidNotExecuteException(e.Message);
                        throw;
                    }
                    finally
                    {
                        node.FunctionalData.SchedulerData.EndTime=DateTime.Now;
                        node.FunctionalData.SchedulerData.TotalTime+=(node.FunctionalData.SchedulerData.EndTime-node.FunctionalData.SchedulerData.StartTime);
                        if (runNodeSingleThread!=null && runNodeSingleThread.IsAlive)
                        {
                            //Timed out or stopped
                            runNodeSingleThread.Abort();
                            // Wait for the thread to terminate.
                            runNodeSingleThread.Join();
                        }
                    }
                }
                catch (ThreadAbortException)
                {
                    EventSender.NodeResultSkip(node, "The run was aborted");
                }

                //determine if this is "pass" or skip, and break if it is
                if (runException!=null && runException is DidNotExecuteException)
                {
                    EventSender.NodeResultSkip(node, runException.Message);
                    break;
                }
                else if (node.FunctionalData.ExpectedException==null || settings.DryRun) //we expect no exception
                {
                    if (runException!=null) //got an unexpected exception
                    {
                        EventSender.NodeResultFail(node, "An exception was thrown.", runException);
                    }
                    else //and we got no exception
                    {
                        //If timeout, just break and no retry
                        if (isTimeOut)
                        {
                            EventSender.NodeResultTimeOut(node);
                            break;
                        }

                        //it passed
                        EventSender.NodeResultPass(node);
                        break;
                    }
                }
                else //we expect an exception
                {
                    if (runException==null) //we got none
                    {
                        EventSender.NodeResultFail(node, "No exception thrown, but we expected one of type "+node.FunctionalData.ExpectedException.Name, null);
                    }
                    else if (runException.GetType()!=node.FunctionalData.ExpectedException) //got wrong one
                    {
                        EventSender.NodeResultFail(node, "Expected an exception of type "+node.FunctionalData.ExpectedException.Name+", but got one of type "+runException.GetType().Name+": "+runException, runException);
                    }
                    else //got expected one
                    {
                        EventSender.NodeResultPass(node);
                        break;
                    }
                }
            }
        }

        //Runs a list of nodes
        private void RunNodeList(IEnumerable<TestNode> nodes)
        {
            TestNode groupNode=null;
            foreach (TestNode node in nodes)
            {
                groupNode=node.Parent;
                break;
            }

            if (groupNode!=null)
            {
                EventSender.NodeGroupStart(groupNode);
                groupNode.FunctionalData.SchedulerData.StartTime=DateTime.Now;
            }

            //run them
            try
            {
                foreach (TestNode node in nodes)
                {
                    if (node.FunctionalData!=null) //functional nodes only
                    {
                        if (!node.FunctionalData.SchedulerData.IsProcessed) //if we have not already processed this node
                        {
                            if (!settings.AllowAsync || node.FunctionalData.AsyncGroup==0) //it should run alone
                            {
                                RunNode(node);
                            }
                            else //it should run as part of a parallel group
                            {
                                //collect all nodes in the list that belong to the same group
                                List<TestNode> parallelList=new List<TestNode>();
                                foreach (TestNode ps in nodes)
                                {
                                    if (ps.FunctionalData!=null && ps.FunctionalData.AsyncGroup==node.FunctionalData.AsyncGroup)
                                    {
                                        ps.FunctionalData.SchedulerData.IsProcessed=true; //we are handling this now
                                        if (ps.FunctionalData.Enabled)
                                        {
                                            parallelList.Add(ps);
                                        }
                                    }
                                }

                                //run that group of them
                                uint maxThreads = 64;
                                uint threadDelay = 10;

                                if (node.Parent!=null)
                                {
                                    maxThreads=node.Parent.FunctionalData.ChildrenMaxParallelThreads;
                                    threadDelay=node.Parent.FunctionalData.ChildrenParallelThreadDelay;
                                }

                                if (parallelList.Count>0)
                                {
                                    ParallelRunner.Run(AsyncRunNodeCallback, (uint)parallelList.Count, maxThreads, parallelList.ToArray(), threadDelay);
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                if (groupNode!=null)
                {
                    groupNode.FunctionalData.SchedulerData.EndTime=DateTime.Now;
                    groupNode.FunctionalData.SchedulerData.TotalTime+=(groupNode.FunctionalData.SchedulerData.EndTime-groupNode.FunctionalData.SchedulerData.StartTime);
                    EventSender.NodeGroupFinish(groupNode);
                }
            }
        }

        //Callback for running nodes in parallel
        public void AsyncRunNodeCallback(uint num, object array)
        {
            RunNode(((TestNode[])array)[(int)num]);
        }

        #endregion // Running Code
    }

    /// <summary>
    /// Used to serialize a single run's worth of data to a file.
    /// </summary>
    [Serializable]
    public class SerializedRunResults
    {
        public List<SerializableDictionary<string, FunctionalSchedulerNodeData>> SchedulerData { get; set; }
        public List<Report.ReportLine> LogLines { get; set; }
    }
}
