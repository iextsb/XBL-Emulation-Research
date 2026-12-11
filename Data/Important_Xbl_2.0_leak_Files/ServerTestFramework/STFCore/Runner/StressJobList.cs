using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Xml;
using System.Reflection;
using ServerTestFramework;
using ServerTestFramework.Runner;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.Runner
{
    public class StressJob
    {
        // Member vars
        private string          name;
        private bool            IsDynamicTest = false;
        private ConstructorInfo ci;
        private TestResult      results = null;

        public double           TriggerTimeLeft; //used by the TPS scheduler (measured in seconds)

        private TestNode        testbase = null;

        // Properties
        public string       Name            {get {return name;}}
        public TestResult   Results         {get {return results;}}
        public TestNode     BaseNode        { get { return testbase; } }

        // Setting this to true will create a new test object  for every transaction.  Setting to false will cause us to cache the object and re-use it, saving lots and lots of instantiations.  I personally went from 6,800 TPS to 10,500 TPS clientside with this one change.
        public bool AlwaysInstantiate
        {
            get { return testbase.StressData.AlwaysInstantiate; }
            set { testbase.StressData.AlwaysInstantiate = value; }
        }

        public float TargetTPS
        {
            get 
            {
                return testbase.StressData.TargetTPS;
            } 
            set 
            {
                testbase.StressData.TargetTPS = value; 
                if (results != null) 
                    results.TargetTps = value; 
            }
        }

        public float Priority
        {
            get
            {
                return testbase.StressData.Priority;
            }
            set
            {
                float delta = value - testbase.StressData.Priority;
                testbase.StressData.Priority = value;
                if (PriorityChanged != null)
                    PriorityChanged(this, delta);
            }
        }

        public bool Succeeded
        {
            get
            {
                return (
                    Results.Passed >= BaseNode.StressData.Validation.MinPassed &&
                    Results.Failed <= BaseNode.StressData.Validation.MaxFailed &&
                    Results.TotalTPS >= BaseNode.StressData.Validation.MinTotalTPS &&
                    Results.RunningTPS >= BaseNode.StressData.Validation.MinRunningTPS
                    );
            }
        }

        /// <summary>
        /// Constructor for dynamic test cases
        /// </summary>
        /// <param name="suiteName"></param>
        /// <param name="type"></param>
        /// <param name="priority"></param>
        /// <param name="testname"></param>
        /// <param name="allResults"></param>
        public StressJob(TestNode node, float priority, string testname, TestResultCollection allResults)
        {
            testbase=node;
            ci = node.GetType().GetConstructor(Type.EmptyTypes);
            Priority = priority;
            name =testname;
            IsDynamicTest=true;
            results = allResults.CreateTestResult(Name);
        }

        /// <summary>
        /// Regular constructor
        /// </summary>
        /// <param name="suiteName"></param>
        /// <param name="type"></param>
        /// <param name="priority"></param>
        /// <param name="allResults"></param>
        public StressJob(TestNode node, float priority, TestResultCollection allResults)
        {
            name = node.FullName;
            testbase=node;
            ci = node.GetType().GetConstructor(Type.EmptyTypes);
            Priority = priority;
            results = allResults.CreateTestResult(Name);
        }

        /// <summary>
        /// Regular constructor
        /// </summary>
        /// <param name="suiteName"></param>
        /// <param name="type"></param>
        /// <param name="allResults"></param>
        public StressJob(Type type, TestResultCollection allResults)
        {
            name = type.Name;
            ci = type.GetConstructor(Type.EmptyTypes);
            Priority = 0;
            results = allResults.CreateTestResult(Name);
        }

        public TestNode CreateInstance()
        {
            // We are not supposed to cache the object, we should create it every
            // single time.
            if (AlwaysInstantiate)
            {
                if (IsDynamicTest)
                {
                    /*DynamicStressTestBase tbDynamic =(DynamicStressTestBase)ci.Invoke(null);
                    tbDynamic.Initialize(name);
                    return tbDynamic;*/
                    CoreGlobal.RO.Fatal("If you see this, contact the maintainers.  'IsDynamicTest' has unknown purpose and isn't handled.");
                }
                else 
                {
                    TestNode tb = (TestNode)testbase.Clone(); //clone rather than construct, so we have all our prerun and type-specific data still
                    return tb;
                }
            }

                // If we haven't stored the testbase yet, let's call the constructor and
                // store the object. Once. Be careful of multithreading.
            else if (testbase == null)
            {
                // I don't want to lock the obect every time this function gets called --
                // it gets called a lot. We only need the lock for the constructor call.
                // So we're moving the lock to after the check, then we'll have to check 
                // again after acquiring the lock. 
                lock (this)
                {
                    if (testbase != null)
                        return testbase;

                    //How could this happen?  Creating it directly doesn't sound right...
                    CoreGlobal.RO.Warn("Unexpected null case hit in StressJobList");
                    testbase = (TestNode)ci.Invoke(null);
                }
            }
            // Else return cached object.
            return testbase;
        }

        public event PriorityChangedHandler PriorityChanged;
    }

    public delegate void PriorityChangedHandler(StressJob sj, float oldPrioity);

    public class StressJobList : CollectionBase, IEnumerable
    {
        #region Properties and Backing

        //used by the priority scheduler only
        private float totalPriority = 0;
        public float TotalPriority {get {return totalPriority;}}

        private TestResultCollection _test_results;

        /// <summary>
        /// The test results used by this job list.
        /// </summary>
        public TestResultCollection TestResults
        {
            get { return _test_results; }
            set { _test_results = value; }
        }

        #endregion

        /// <summary>
        /// Creates an empty job list.
        /// </summary>
        public StressJobList()
        {
            _test_results = new TestResultCollection();
        }

        /// <summary>
        /// Adds a node to this job list.
        /// </summary>
        /// <param name="node">The node to add.</param>
        /// <returns>A List of the StressJobs added.</returns>
        public List<StressJob> AddNode (TestNode node)
        {
            return AddNodes(new TestNode[] { node });
        }

        /// <summary>
        /// Adds nodes to this job list.
        /// </summary>
        /// <param name="rootNodes">The nodes to add.</param>
        /// <returns>A List of the StressJobs added.</returns>
        public List<StressJob> AddNodes (IEnumerable<TestNode> rootNodes)
        {
            //first flatten the tree into a list of stress nodes
            List<TestNode> flatList = new List<TestNode>();

            foreach (TestNode node in rootNodes)
            {
                FindStressCases(node, flatList);
            }

            //add them
            List<StressJob> ans = new List<StressJob>(flatList.Count);

            foreach (TestNode item in flatList)
            {
                float priority = item.StressData.Priority;
                float targetTPS = item.StressData.TargetTPS;

                StressJob sj = new StressJob(item, priority, TestResults);
                sj.TargetTPS = targetTPS;
                totalPriority += priority;
                sj.PriorityChanged += new PriorityChangedHandler(sj_PriorityChanged);

                List.Add(sj);
                ans.Add(sj);
            }

            return ans;
        }

        /// <summary> Removes a specific root node and all children from the list. </summary>
        public void RemoveNode(TestNode root)
        {
            //first flatten the tree into a list of stress nodes
            List<TestNode> flatList = new List<TestNode>();
            FindStressCases(root, flatList);

            //find all the stress jobs for these nodes
            List<StressJob> ans = new List<StressJob>(flatList.Count);

            foreach (StressJob job in List)
            {
                foreach (TestNode n in flatList)
                {
                    if (n.FullName==job.Name)
                    {
                        ans.Add(job);
                    }
                }
            }

            //remove them
            foreach (StressJob job in ans)
            {
                List.Remove(job);
            }
        }

        /// <summary>
        /// Recursively finds the stress tests for the given node, adding them to the list.
        /// </summary>
        /// <param name="node">The node to search.</param>
        /// <param name="list">The place to add stress nodes to.</param>
        internal void FindStressCases(TestNode node, List<TestNode> list)
        {
            if (node.StressData==null) return;

            if (node.ChildrenCount>0) //we have children to do
            {
                foreach (TestNode child in node.Children)
                {
                    FindStressCases(child, list);
                }
            }
            else //we are a leaf
            {
                list.Add(node);
            }
        }

        public void AddJob(StressJob sj)
        {
            totalPriority += sj.Priority;
            List.Add(sj);
        }

        private void sj_PriorityChanged(StressJob sj, float delta)
        {
            totalPriority += delta;
        }
    }
}
